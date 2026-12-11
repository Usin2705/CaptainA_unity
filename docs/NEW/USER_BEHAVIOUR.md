# User Behaviour Events (client)

How the Unity client records what learners do in the Automatic Speaking Assessment (ASA)
and sends it to the server. Server contract: dta-server `docs/USER_EVENTS.md` and
`app/models/events.py`.

Status: first draft. The system is in `Assets/Scripts/UserBehaviour/`, in the
`SaySuomi.UserBehaviour` namespace, but is not yet
called from the ASA screens (see [Wiring](#wiring)). This copy describes the wiring for the
new [navigation system](NAVIGATION.md), and replaces `docs/USER_BEHAVIOUR.md` at cutover.

## How it works

1. **Session.** Events are only recorded inside an ASA session. It starts when the learner
   taps **Automatic Speaking Assessment** (`StartSession()` sends `asa_session_started`
   with a new `asa_session_id`) and ends only when they quit: leaving the assessment
   (`EndSession()`), closing the app, or 30 s or more in the background (after which a new
   session starts on the task list). Ending closes any open
   panels, then sends `asa_session_ended`. Outside a session every call does nothing.
2. **Record.** Each event is checked against the server's rules (ids ≥ 1, depth 0–1, and
   a dimension in range, since it is cast from a popup index). Invalid ones are logged
   and skipped. Valid ones get an
   `event_id` and a UTC timestamp and are written to `user_events_outbox.json` straight away.
3. **Send.** Every 60 s, at 20 queued events, and when a session ends, queued events are
   posted to `Secret.ASA_EVENTS_URL` in batches of ≤ 100, one session per batch.
4. **Response.**

   | Status                     | Action                                       |
   | -------------------------- | -------------------------------------------- |
   | 2xx                        | Remove batch.                                |
   | 400/413/415/422, other 4xx | Remove batch, log error (client bug).        |
   | 403/404/409                | Remove batch, log warning (no consent/user). |
   | 5xx, 429, offline          | Keep batch; the next 60 s tick retries.      |

   A resent event keeps its `event_id`, so the server stores it once.

## Panels

A panel event says _which_ panel and _what it shows_; the manager adds `active`.

- `PanelOpened(p)` sends `active: true`; `PanelClosed<T>()` sends `active: false` with the
  same `task_id`/`dimension`, so the server can pair them into durations.
- Opening a panel that is already open is ignored; opening it with new content (another
  task) closes the old one first. Closing one that is not open is ignored. So calls can
  live in `OnEnable`/`OnDisable`.
- `PanelEventWatcher.Attach(go, () => new LoadingModalToggled(id))` reports a script-less
  popup from its own enable/disable.
- `ScrollDepthReporter.Attach(scrollRect, depth => ...)` reports scroll depth once a
  learner's scroll comes to rest (0 = top, 1 = bottom). Programmatic resets do not count.

## Events

| Event                          | Properties                           | Call                                              |
| ------------------------------ | ------------------------------------ | ------------------------------------------------- |
| `asa_session_started`          | –                                    | `UserEvents.StartSession()`                       |
| `asa_session_ended`            | `reason`: quit/timeout/error         | `UserEvents.EndSession(reason)`                   |
| `task_selection_panel_toggled` | `active`                             | `PanelOpened(new TaskSelectionPanelToggled())`    |
| `profile_panel_toggled`        | `active`                             | `PanelOpened(new ProfilePanelToggled())`          |
| `task_panel_toggled`           | `active`, `task_id`                  | `PanelOpened(new TaskPanelToggled(id))`           |
| `loading_modal_toggled`        | `active`, `task_id`                  | `PanelOpened(new LoadingModalToggled(id))`        |
| `feedback_panel_toggled`       | `active`, `task_id`, `assessment_id` | `PanelOpened(new FeedbackPanelToggled(id, aid))`  |
| `info_modal_toggled`           | `active`, `task_id`                  | `PanelOpened(new InfoModalToggled(id))`           |
| `dimension_modal_toggled`      | `active`, `task_id`, `dimension`     | `PanelOpened(new DimensionModalToggled(id, dim))` |
| `mic_button_clicked`           | `button_id`, `task_id`               | `Track(new MicButtonClicked(button, id))`         |
| `profile_panel_scrolled`       | `depth`                              | `Track(new ProfilePanelScrolled(depth))`          |
| `feedback_panel_scrolled`      | `depth`, `task_id`                   | `Track(new FeedbackPanelScrolled(depth, id))`     |

`task_id` is the server id (1-based): use `ASATaskScreen.CurrentServerTaskId`, not the array index.

To add an event: copy the closest struct in `UserEventModels.cs`, change `Name`, fields,
`Validate` and `WriteProperties`, and keep it in step with `events.py`.

## Lifecycle on a phone

| Situation                        | What happens                                                                                                                                                               |
| -------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| App goes to background           | Time it was left saved; queued events sent.                                                                                                                                |
| Back in under 30 s               | Same session continues.                                                                                                                                                    |
| Back after 30 s or more          | Session ends as `timeout` at the time it was left. A new session (new `asa_session_id`) starts on the task list, and `UserEvents.SessionTimedOut` tells the UI to show it. |
| App killed in background / crash | Next launch ends that session as `timeout` at last-seen time.                                                                                                              |
| App quits normally               | Session ends as `quit`.                                                                                                                                                    |
| Account deleted                  | `UserEvents.Forget()` drops the session and queue unsent.                                                                                                                  |
| Offline                          | Events stay queued; max 200 on device, oldest dropped first.                                                                                                               |

## Files

| File                                 | Role                                                           |
| ------------------------------------ | -------------------------------------------------------------- |
| `UserEvents.cs`                      | Public API the screens call.                                   |
| `UserEventManager.cs`                | Session, open panels, recording, send loop. Created at launch. |
| `UserEventModels.cs`                 | One struct per server event, plus enums and rules.             |
| `UserEventOutbox.cs`                 | On-device queue (JSON file, max 200).                          |
| `UserEventSender.cs`                 | One HTTP POST; maps status codes to outcomes.                  |
| `Assets/Scripts/Utils/JsonWriter.cs` | Minimal JSON writer for the payload (`SaySuomi.Utils`).        |
| `PanelEventWatcher.cs`               | Reports popup open/close from enable/disable.                  |
| `ScrollDepthReporter.cs`             | Reports scroll depth at rest.                                  |

## Wiring

Not done yet. Where the calls belong:

- **Start:** `StartSession()` in `ASATaskListScreen.OnEnable`, where `onboarding.ShowIfNeeded()`
  returns false. It starts nothing while a session is running, so returning from a task is fine.
  Also in `ASAOnboarding.GetUserInput` once the server confirms the user: a first-time learner has
  no guid before then, and the task list is already open under the form, so its `OnEnable` does
  not run again.
- **End:** leaving the assessment → `EndSession()`: `Navigator.TabChanged` to any tab other than
  Advanced. Back on the task list selects Home, so this covers back too. Not
  `ASATaskListScreen.OnDisable`: the task list is also disabled while a task or results cover it.
  Closing the app is automatic. `NetworkManager.ClearLocalASAData` → `Forget()`.
- **Task list / profile:** open in `OnEnable`, close in `OnDisable`. The task list is disabled
  while a task or results cover it, so it reports as closed during that time. The profile is its
  own tab, so it closes when the learner leaves that tab.
- **Task panel:** open in `ASATaskScreen.DisplayTask`, close in `OnDisable`. The task screen
  no longer stays active under the task list. It is also disabled while results cover it,
  so `task_panel_toggled` now closes when results open, not at "new task". Check that the
  server's durations still mean what is intended.
- **Mic:** `Track(...)` in the record/stop/replay click handlers wired in
  `ASATaskScreen.Awake`. Only taps count, so not in `StopRecord`: the timer running out and
  the back button also call it.
- **Popups:** `PanelEventWatcher` on the loading, info and dimension popups; ids from
  `asrResultASA` in the results screen. It can sit alongside `ModalScreen.Attach`.
- **Scroll:** `ScrollDepthReporter` on the results and profile scroll views.
- **Timeout:** subscribe to `UserEvents.SessionTimedOut` in `ASATaskListScreen.Bind`, which runs
  once at launch, and unsubscribe in `OnDestroy`. Not in `OnEnable`, because `OnDisable` would stop
  listening while a task covers the task list. The handler calls
  `Navigator.PopTo<ASATaskListScreen>()`, which closes everything above the task list, including
  popups. `ASATaskScreen.OnDisable` cancels a recording in progress.

## Open questions

- What should trigger `reason: error`? Nothing does yet.
