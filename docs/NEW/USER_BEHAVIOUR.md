# User Behaviour Events (client)

How the Unity client records what learners do in the Automatic Speaking Assessment (ASA)
and sends it to the server. Server contract: dta-server `docs/USER_EVENTS.md` and
`app/models/events.py`.

Status: wired into the ASA screens (see [Wiring](#wiring)). The system is in
`Assets/Scripts/UserBehaviour/`, in the `SaySuomi.UserBehaviour` namespace. This copy describes
the wiring for the new [navigation system](NAVIGATION.md), and replaces `docs/USER_BEHAVIOUR.md`
at cutover.

## How it works

1. **Session.** Events are only recorded inside an ASA session. It starts when an onboarded
   learner opens the task list or profile tab (`StartSession()` sends `asa_session_started`
   with a new `asa_session_id`) and ends only when they quit: selecting a tab outside the
   assessment (`EndSession()`), closing the app, or 30 s or more in the background (after which
   the learner is returned to Home). Ending closes any open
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
  learner's scroll comes to rest (0 = top, 1 = bottom). Programmatic resets do not count, and
  nothing is reported while the content fits on the screen.

## Events

| Event                           | Properties                           | Call                                              |
| ------------------------------- | ------------------------------------ | ------------------------------------------------- |
| `asa_session_started`           | –                                    | `UserEvents.StartSession()`                       |
| `asa_session_ended`             | `reason`: quit/timeout/error         | `UserEvents.EndSession(reason)`                   |
| `task_selection_panel_toggled`  | `active`                             | `PanelOpened(new TaskSelectionPanelToggled())`    |
| `profile_panel_toggled`         | `active`                             | `PanelOpened(new ProfilePanelToggled())`          |
| `task_panel_toggled`            | `active`, `task_id`                  | `PanelOpened(new TaskPanelToggled(id))`           |
| `loading_modal_toggled`         | `active`, `task_id`                  | `PanelOpened(new LoadingModalToggled(id))`        |
| `feedback_panel_toggled`        | `active`, `task_id`, `assessment_id` | `PanelOpened(new FeedbackPanelToggled(id, aid))`  |
| `info_modal_toggled`            | `active`, `task_id`                  | `PanelOpened(new InfoModalToggled(id))`           |
| `dimension_modal_toggled`       | `active`, `task_id`, `dimension`     | `PanelOpened(new DimensionModalToggled(id, dim))` |
| `mic_button_clicked`            | `button_id`, `task_id`               | `Track(new MicButtonClicked(button, id))`         |
| `task_selection_panel_scrolled` | `depth`                              | `Track(new TaskSelectionPanelScrolled(depth))`    |
| `task_panel_scrolled`           | `depth`, `task_id`                   | `Track(new TaskPanelScrolled(depth, id))`         |
| `profile_panel_scrolled`        | `depth`                              | `Track(new ProfilePanelScrolled(depth))`          |
| `feedback_panel_scrolled`       | `depth`, `task_id`                   | `Track(new FeedbackPanelScrolled(depth, id))`     |

`task_id` is the server id (1-based): use `ASATaskScreen.CurrentServerTaskId`, not the array index.

To add an event: copy the closest struct in `UserEventModels.cs`, change `Name`, fields,
`Validate` and `WriteProperties`, and keep it in step with `events.py`.

## Lifecycle on a phone

| Situation                        | What happens                                                                                                                                                                    |
| -------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| App goes to background           | Time it was left saved; queued events sent.                                                                                                                                     |
| Back in under 30 s               | Same session continues.                                                                                                                                                         |
| Back after 30 s or more          | Session ends as `timeout` at the time it was left, and `UserEvents.SessionTimedOut` sends the learner to Home. The next visit to the task list or profile starts a new session. |
| App killed in background / crash | Next launch ends that session as `timeout` at last-seen time.                                                                                                                   |
| App quits normally               | Session ends as `quit`.                                                                                                                                                         |
| Account deleted                  | `UserEvents.Forget()` drops the session and queue unsent.                                                                                                                       |
| Offline                          | Events stay queued; max 200 on device, oldest dropped first.                                                                                                                    |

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

- **Session:** `ASASession.Start()` calls `StartSession()` and subscribes to
  `Navigator.TabChanged`. Selecting a tab other than the task list or profile calls `EndSession()`.
  Back on an ASA tab selects Home, so this covers back too. It subscribes on the first start,
  because `Bind` runs before Navigator exists on screens that are active in the scene.
- **Start:** `ASATaskListScreen.OnEnable`, once `onboarding.ShowIfNeeded()` returns false, and
  `ASAProfileScreen.OnEnable`, once onboarding is complete. The profile is its own tab, so it can
  start the session, and moving between the two ASA tabs keeps it. Also in
  `ASAOnboarding.GetUserInput` once the server confirms the user, through the callback
  `ASATaskListScreen` passes to `Bind`: the task list is already open under the form, so its
  `OnEnable` does not run again. `ASAUser.Clear` calls `Forget()` first.
- **Task list / profile:** open in `OnEnable`, close in `OnDisable`. The task list is disabled
  while a task or results cover it, so it reports as closed during that time.
- **Task panel:** open in `ASATaskScreen.DisplayTask`, because `OnEnable` runs before the task is
  known, and close in `OnDisable`. It is also disabled while results cover it, so
  `task_panel_toggled` closes when results open. Results never return to the task screen.
- **Mic:** `TrackMicButton(...)` in the click handlers of the record, stop and replay buttons in
  `ASATaskScreen`. Only taps count, so not in `StopRecording`: the timer running out and back also
  call it.
- **Results:** `FeedbackPanelToggled` first in `ASAResultsScreen.OnEnable`, so the results open
  before the info popup that can appear on top of them.
- **Popups:** `PanelEventWatcher` on `TaskSendingModal`, which adds its own, and on the info and
  dimension popups in `ASAResultsScreen.Bind`, alongside their `ModalScreen`. Ids come from
  `NetworkManager.Assessment`, and the popup index is the score order, which `ScoreDimension`
  follows.
- **Scroll:** `ScrollDepthReporter` on the results ScrollView, on the task text's scroll view,
  and on the task list's and the profile screen's own ScrollRect. Not on the background form,
  which is open before consent is sent and the session starts.
- **Timeout:** `ASATaskListScreen.Bind` subscribes to `UserEvents.SessionTimedOut`, and
  `OnDestroy` unsubscribes. Not in `OnEnable`, because `OnDisable` would stop listening while a
  task covers the task list. The handler selects Home, which closes everything in the
  assessment, and `ASATaskScreen.OnDisable` cancels a recording. A popup waiting on the server
  (`Dismissible` false) stays open, because `SelectTab` does not close those. Nothing is recorded
  from then until the learner next opens the task list or profile.
- **Language:** the `LanguageDropdown` prefab uses `Assets/Scripts/Utils/LanguageDropdown.cs`,
  shared with the legacy scene, which already calls `LanguagePicked`.

## Open questions

- What should trigger `reason: error`? Nothing does yet.
