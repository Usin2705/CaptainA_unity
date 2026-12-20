# User Behaviour Events (client)

How the Unity client records what learners do in the Automatic Speaking Assessment (ASA)
and sends it to the server. Server contract: dta-server `docs/USER_EVENTS.md` and
`app/models/events.py`.

Status: wired into the ASA screens (see [Wiring](#wiring)). The system is in
`Assets/Scripts/UserBehaviour/`, in the `SaySuomi.UserBehaviour` namespace. For how the screens
open and close, see [Navigation](NAVIGATION.md).

## How it works

1. **Session.** Events are only recorded inside an ASA session. It starts when an onboarded
   learner opens the task list or profile tab (`StartSession()` sends `asa_session_started`
   with a new `asa_session_id`) and ends only when they quit: selecting a tab outside the
   assessment (`EndSession()`), closing the app, or 30 s or more in the background (after which
   the learner is returned to Home). Ending closes any open
   panels, except after a kill or crash (see [Lifecycle](#lifecycle-on-a-phone)), then sends
   `asa_session_ended`. Outside a session every call does nothing.
2. **Record.** Each event is checked against the server's rules (ids ≥ 1, depth 0–1, and
   a dimension in range, since it is cast from a modal index). Invalid ones are logged
   and skipped. Valid ones get an
   `event_id` and a UTC timestamp and are written to `user_events_outbox.json` straight away.

   Only the server checks the rest. An `occurred_at` over 30 days old or over 5 minutes
   ahead of the server clock drops that event, and the batch still gets a normal 202. An
   `app_version` that is over 32 characters or does not match `^[0-9A-Za-z.+-]+$` gets a
   422 for the whole batch.

3. **Send.** At launch, every 60 s, at 20 queued events, when a session ends and when the
   app goes to the background, queued events are posted to `Secret.ASA_EVENTS_URL` in
   batches of ≤ 200. A batch shares one guid, session and app version.
4. **Response.**

   | Status                     | Action                                       |
   | -------------------------- | -------------------------------------------- |
   | 2xx                        | Remove batch.                                |
   | 400/413/415/422, other 4xx | Remove batch, log error (client bug).        |
   | 403/404/409                | Remove batch, log warning (no consent/user). |
   | 5xx, 429, offline          | Keep batch; the next send retries.           |

   A resent event keeps its `event_id`, so the server stores it once.

## Panels

A panel event says _which_ panel and _what it shows_; the manager adds `active`.

- `PanelOpened(p)` sends `active: true`; `PanelClosed<T>()` sends `active: false` with the
  same `task_id`/`dimension`, so the server can pair them into durations.
- Opening a panel that is already open is ignored; opening it with new content (another
  task) closes the old one first. Closing one that is not open is ignored. So calls can
  live in `OnEnable`/`OnDisable`.
- `PanelEventWatcher.Attach(go, () => new LoadingModalToggled(id))` reports a script-less
  modal from its own enable/disable.
- `ScrollDepthReporter.Attach(scrollRect, depth => ...)` reports scroll depth once a
  learner's scroll comes to rest (0 = top, 1 = bottom). Programmatic resets do not count, and
  nothing is reported while the content fits on the screen.
- Panels can overlap. The task panel stays open behind the loading modal, so its durations
  include loading. It closes when the results open, so they do not include results.

## Events

| Event                           | Properties                           | Call                                              |
| ------------------------------- | ------------------------------------ | ------------------------------------------------- |
| `asa_session_started`           | `language` (see below)               | `UserEvents.StartSession()`                       |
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
| `language_changed`              | `from_language`, `to_language`       | `UserEvents.LanguagePicked(from, to)`             |

`task_id` is the server id (1-based): use `ASATaskScreen.CurrentServerTaskId`, not the array index.

`language_changed` uses Unity locale codes (`en`, `fi`, `fa`, ...). `LanguageDropdown` calls
`LanguagePicked` on every pick. Inside a session the event is sent at once. A pick outside a
session cannot be sent then, so the manager remembers the language the server last heard about,
and the next session start sends one `language_changed` from it to the current language, right
after `asa_session_started`. Switching back before then sends nothing.

`asa_session_started` also carries `language`, the app language when the session starts,
so every session's language is known even if the learner never changes it. It needs the
server release that accepts the property to be live before the app ships: an older server
rejects an event with an unknown property, so every session start would be lost. To ship
against an older server, set `SendSessionLanguage` in `UserEventManager.cs` to false.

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

After a kill or crash:

- Panels that were open are not closed, because the list of open panels is only in memory.
  The server leaves their `closed_at` and `duration_ms` as NULL.
- Last-seen time is the last recorded event or the time the app was left, and only the time
  the app was left is always written to disk straight away. A crash in the foreground can
  lose the newest value, so the session ends at an older saved time, or at the next launch
  if none was saved.

## Files

| File                                 | Role                                                           |
| ------------------------------------ | -------------------------------------------------------------- |
| `UserEvents.cs`                      | Public API the screens call.                                   |
| `UserEventManager.cs`                | Session, open panels, recording, send loop. Created at launch. |
| `UserEventModels.cs`                 | One struct per server event, plus enums and rules.             |
| `UserEventOutbox.cs`                 | On-device queue (JSON file, max 200).                          |
| `UserEventSender.cs`                 | One HTTP POST; maps status codes to outcomes.                  |
| `Assets/Scripts/Utils/JsonWriter.cs` | Minimal JSON writer for the payload (`SaySuomi.Utils`).        |
| `PanelEventWatcher.cs`               | Reports modal open/close from enable/disable.                  |
| `ScrollDepthReporter.cs`             | Reports scroll depth at rest.                                  |

## Wiring

- **Session:** `ASASession.Start()` calls `StartSession()` and subscribes to
  `Navigator.TabChanged` and `UserEvents.SessionTimedOut`. Selecting a tab other than the task list or profile calls `EndSession()`.
  Back on an ASA tab selects Home, so this covers back too. It subscribes on the first start,
  because `Bind` runs before Navigator exists on screens that are active in the scene.
- **Start:** `ASATaskListScreen.OnEnable`, once `onboarding.ShowIfNeeded()` returns false, and
  `ASAProfileScreen.OnEnable`, once onboarding is complete. The profile is its own tab, so it can
  start the session, and moving between the two ASA tabs keeps it. Also in
  `ASAOnboarding.FinishSending` once the server confirms the user, through the callback
  `ASATaskListScreen` passes to `Bind`: the task list is already open under the form, so its
  `OnEnable` does not run again. `ASAUser.Clear` calls `Forget()` first.
- **Task list / profile:** open in `OnEnable`, close in `OnDisable`. The task list is disabled
  while a task or results cover it, so it reports as closed during that time.
- **Task panel:** open in `ASATaskScreen.DisplayTask`, because `OnEnable` runs before the task is
  known, and close in `OnDisable`. It is also disabled while results cover it, so
  `task_panel_toggled` closes when results open. Results never return to the task screen.
- **Mic:** `TrackMicButton(...)` in the click handlers of the record, stop and replay buttons in
  `ASATaskScreen`. Only taps count, so not in `OnRecorded`, which also runs when the countdown or back
  ends a recording. The stop-replay button is not tracked.
- **Results:** `FeedbackPanelToggled` first in `ASAResultsScreen.OnEnable`, so the results open
  before the info modal that can appear on top of them.
- **Modals:** `PanelEventWatcher` on `ASATaskSendingModal`, which adds its own, and on the info and
  dimension modals in `ASAResultsScreen.Bind`, alongside their `ModalScreen`. Ids come from
  `NetworkManager.Assessment`, and the modal index is the score order, which `ScoreDimension`
  follows.
- **Scroll:** `ScrollDepthReporter` on the results ScrollView, on the task text's scroll view,
  and on the task list's and the profile screen's own ScrollRect. Not on the background form,
  which is open before consent is sent and the session starts.
- **Timeout:** `ASASession` handles `UserEvents.SessionTimedOut`, because it can happen on any screen
  in the assessment. The handler selects Home, which closes everything in the
  assessment, and `ASATaskScreen.OnDisable` cancels a recording. A modal waiting on the server
  (`Dismissible` false) stays open, because `SelectTab` does not close those. Nothing is recorded
  from then until the learner next opens the task list or profile.
- **Language:** the `LanguageDropdown` prefab uses `Assets/Scripts/Utils/LanguageDropdown.cs`,
  shared with the old UI, which calls `LanguagePicked`.

## Open questions

- What should trigger `reason: error`? Nothing does yet.
