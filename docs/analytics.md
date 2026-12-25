# How Beacon measures alerts

[Back to Beacon](../README.md) · [Implementation](../Analytics.cs)

Beacon can observe when it receives a preview and when you press **Mark read** or **Later** on the PC. It can't tell whether you opened or answered a message on your phone. If iCloud sync delays a message, its chart entry reflects when it reached Beacon.

## Reading the dashboard

| Metric | Definition |
| --- | --- |
| Daily or weekly counts | Original alerts in the last 14 calendar days or 12 calendar weeks, including the current partial period. Weeks start on Monday. |
| Peak hour and heatmap | Original alerts grouped by the PC's local hour and day of week over the selected period. Repeated reminders don't count as new messages. |
| Median time to read | Time between a banner and **Mark read** for completed read actions, including reminders. |
| Reminder reads within 5 minutes | Reminder banners marked read within five minutes, divided by reminders at least five minutes old. Snoozing again doesn't count as reading. |

The date selector applies to the charts, counts and peak hour. The other metrics use all eligible events still on the PC.

## What counts as a miss?

An original alert counts as missed if you take no action in Beacon in the first five minutes. Both **Mark read** and **Later** count as actions. An alert that arrived two minutes ago is too new to classify.

For example, if you press **F2** after 20 seconds and dismiss the reminder a minute after it returns, that's one message, no missed original alert and one successful reminder. Replying from your phone without pressing either button can still register as a miss.

## How the estimates work

### Miss risk

The model needs at least 40 original alerts at least five minutes old, spanning three or more dates, with at least five misses and five timely actions. Until then the panel displays its learning state.

Beacon fits a regularized logistic regression using the local time of day and a weekend flag. Sine and cosine terms keep midnight close to the end of the previous evening. Sender and message content are excluded.

For evaluation, the model trains on the oldest 80% of eligible examples and predicts the newest 20%. The baseline always predicts the training set's miss rate. The **Brier score** averages the squared difference between the predicted probability and the outcome (1 for a miss, 0 otherwise). Lower is better. If the model scores higher than the baseline, the historical average did better on that sample.

Beacon then refits on all eligible examples to estimate the chance of missing a new alert right now. A short history, changes in routine, closing Beacon or pausing collection before acting can make the estimate misleading.

### Suggested delay

Try different delays using the tray menu. Each delay needs at least three reminder banners that are five minutes old. Once two or more delays qualify, Beacon ranks each using:

```text
(reminders marked read within five minutes + 1) / (eligible reminders + 2)
```

The extra counts temper extreme results from small samples. Ties favor the shorter delay. The suggestion is based on past behavior, so it can't establish that a particular delay caused more responses. Your setting changes only if you apply it.

## Storage and deletion

Beacon keeps up to 4,000 events in `%LOCALAPPDATA%\BeaconMessages\metrics.bin`. Windows DPAPI protects the file for your user account. Each record contains a UTC timestamp, reminder delay, action code and elapsed seconds. The model runs on your PC. Test banners are excluded.

**Pause** stops new analytics collection. **Clear data** deletes the analytics history separately from the inbox. Neither action deletes an iCloud preview.
