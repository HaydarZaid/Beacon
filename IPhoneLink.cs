using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Storage.Streams;

static class WinTasks {
    public static Task<T> AsTask<T>(this IAsyncOperation<T> op){
        var source=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        op.Completed=(o,status)=>{try{source.TrySetResult(o.GetResults());}catch(Exception e){source.TrySetException(e);}};
        return source.Task;
    }
}
// Apple Notification Center Service. Serialize requests so fragments never overlap.
sealed class IPhoneLink:IDisposable {
    static readonly Guid serviceId=new Guid("7905F431-B5CE-4E99-A40F-4B1E122D00D0");
    static readonly Guid sourceId=new Guid("9FBF120D-6301-42D9-8C58-25E699A21DBD");
    static readonly Guid commandsId=new Guid("69D1D8F3-45E1-49A8-9821-9BBDFDAAD9D9");
    static readonly Guid dataId=new Guid("22EAC6E9-24D6-4BB5-BE44-B36ACE7C7BFB");
    BluetoothLEDevice phone;
    GattDeviceService service;
    GattCharacteristic source,commands,data;
    readonly SemaphoreSlim serial=new SemaphoreSlim(1);
    readonly object gate=new object();
    readonly List<byte> fragments=new List<byte>();
    TaskCompletionSource<string[]> response;
    uint current;
    bool justApp;
    volatile bool closed;
    public Action<string,string> Message;
    public Action Lost;
    public bool Connected {get{return !closed&&phone!=null&&phone.ConnectionStatus==BluetoothConnectionStatus.Connected;}}
    static async Task<GattCharacteristic> Characteristic(GattDeviceService service,Guid id){
        var c=await service.GetCharacteristicsForUuidAsync(id,BluetoothCacheMode.Uncached).AsTask();
        if(c.Status!=GattCommunicationStatus.Success||c.Characteristics.Count==0)throw new InvalidOperationException();
        var attr=c.Characteristics[0];attr.ProtectionLevel=GattProtectionLevel.EncryptionRequired;
        return attr;
    }
    static async Task Enable(GattCharacteristic c){
        var state=await c.WriteClientCharacteristicConfigurationDescriptorAsync(GattClientCharacteristicConfigurationDescriptorValue.Notify).AsTask();
        if(state!=GattCommunicationStatus.Success)throw new InvalidOperationException();
    }
    public async Task Connect(string id){
        var device=await BluetoothLEDevice.FromIdAsync(id).AsTask();
        if(device==null)throw new InvalidOperationException();
        if(closed){device.Dispose();return;}
        phone=device;
        if(!phone.DeviceInformation.Pairing.IsPaired)throw new InvalidOperationException();
        var result=await phone.GetGattServicesForUuidAsync(serviceId,BluetoothCacheMode.Uncached).AsTask();
        if(result.Status!=GattCommunicationStatus.Success||result.Services.Count==0)throw new InvalidOperationException();
        if(closed){foreach(var svc in result.Services)svc.Dispose();return;}
        service=result.Services[0];
        source=await Characteristic(service,sourceId);if(closed)return;
        commands=await Characteristic(service,commandsId);if(closed)return;
        data=await Characteristic(service,dataId);if(closed)return;
        data.ValueChanged+=Data;await Enable(data);if(closed)return;
        source.ValueChanged+=Incoming;await Enable(source);if(closed)return;
        phone.ConnectionStatusChanged+=ConnectionChanged;
        phone.GattServicesChanged+=ServiceChanged;
    }
    void ConnectionChanged(BluetoothLEDevice sender,object args){if(!closed&&sender.ConnectionStatus==BluetoothConnectionStatus.Disconnected)Lost();}
    void ServiceChanged(BluetoothLEDevice sender,object args){if(!closed)Lost();}
    static byte[] Bytes(IBuffer b){
        using(var r=DataReader.FromBuffer(b)){byte[] bytes=new byte[b.Length];r.ReadBytes(bytes);return bytes;}
    }
    static bool New(byte[] e){return e.Length==8 && e[0]==0 && (e[1]&4)==0;}
    async void Incoming(GattCharacteristic c,GattValueChangedEventArgs args){
        if(closed)return;
        try{
            var e=Bytes(args.CharacteristicValue);if(!New(e))return;
            uint id=BitConverter.ToUInt32(e,4);
            await serial.WaitAsync().ConfigureAwait(false);
            try{
                if(closed)return;
                var app=await Query(id,true).ConfigureAwait(false);
                if(closed||app==null||app[0]!="com.apple.MobileSMS")return;
                var parts=await Query(id,false).ConfigureAwait(false);
                if(!closed&&parts!=null)Message(parts[0].Length==0?"Messages":parts[0],parts[1].Length==0?"New message":parts[1]);
            }finally{serial.Release();}
        }catch(Exception){if(!closed)Lost();}
    }
    async Task<string[]> Query(uint id,bool app){
        var next=new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock(gate){if(closed)return null;current=id;justApp=app;fragments.Clear();response=next;}
        using(var w=new DataWriter()){
            w.ByteOrder=ByteOrder.LittleEndian;
            w.WriteByte(0);w.WriteUInt32(id);
            if(app)w.WriteByte(0);
            else{w.WriteByte(1);w.WriteUInt16(120);w.WriteByte(3);w.WriteUInt16(500);}
            var state=await commands.WriteValueAsync(w.DetachBuffer(),GattWriteOption.WriteWithResponse).AsTask().ConfigureAwait(false);
            if(state!=GattCommunicationStatus.Success)return null;
        }
        if(await Task.WhenAny(next.Task,Task.Delay(4500)).ConfigureAwait(false)!=next.Task)return null;
        return await next.Task.ConfigureAwait(false);
    }
    internal static string[] Parse(List<byte> b,uint id,bool app){
        if(b.Count<5||b[0]!=0||BitConverter.ToUInt32(b.ToArray(),1)!=id)return null;
        int offset=5;var values=new string[app?1:2];
        for(int i=0;i<values.Length;i++){
            if(b.Count<offset+3||b[offset]!=(app?0:(i==0?1:3)))return null;
            int size=b[offset+1]+(b[offset+2]<<8);offset+=3;
            if(b.Count<offset+size)return null;
            string text=Encoding.UTF8.GetString(b.GetRange(offset,size).ToArray());
            values[i]=System.Text.RegularExpressions.Regex.Replace(text,@"[\p{Cc}\p{Cf}]+"," ").Trim();
            offset+=size;
        }
        return values;
    }
    void Data(GattCharacteristic sender,GattValueChangedEventArgs args){
        try{lock(gate){
            if(closed||response==null||response.Task.IsCompleted)return;
            fragments.AddRange(Bytes(args.CharacteristicValue));
            if(fragments.Count>2048){fragments.Clear();response.TrySetResult(null);return;}
            string[] parsed=Parse(fragments,current,justApp);
            if(parsed!=null){response.TrySetResult(parsed);fragments.Clear();response=null;}
        }}catch(Exception){if(!closed)Lost();}
    }
    public void Dispose(){
        closed=true;
        lock(gate){if(response!=null)response.TrySetResult(null);response=null;fragments.Clear();}
        try{if(source!=null)source.ValueChanged-=Incoming;if(data!=null)data.ValueChanged-=Data;}catch(Exception){}
        try{if(service!=null)service.Dispose();}catch(Exception){}
        if(phone!=null){try{phone.ConnectionStatusChanged-=ConnectionChanged;phone.GattServicesChanged-=ServiceChanged;phone.Dispose();}catch(Exception){}}
    }
    internal static bool Check(){
        byte[] notice={0,0,4,1,42,0,0,0};
        if(!New(notice))return false;notice[1]=4;if(New(notice))return false;
        string name="Alex",text="Lunch? 🍜";
        var packet=new List<byte>{0,42,0,0,0,1,4,0};packet.AddRange(Encoding.UTF8.GetBytes(name));
        packet.AddRange(new byte[]{3,(byte)Encoding.UTF8.GetByteCount(text),0});packet.AddRange(Encoding.UTF8.GetBytes(text));
        for(int i=0;i<packet.Count;i++)if(Parse(packet.GetRange(0,i),42,false)!=null)return false;
        var parts=Parse(packet,42,false);
        return parts!=null&&parts[0]==name&&parts[1]==text&&Parse(packet,43,false)==null;
    }
}
