# Navigation Migration

How the app moves from the old panels to the new navigation system. This file is temporary, and is
deleted after [cutover](#cutover).

> **Status: ready for final checks.** Stages 1 to 5 have passed in Unity, with server paths
> tested against the fake server only. `MainScene` and the original scripts have only had their
> namespaces and folders changed, and otherwise stay untouched until cutover.

| Stage                                          | Code                 | Scene work | Play mode check                 |
| ---------------------------------------------- | -------------------- | ---------- | ------------------------------- |
| 0: Documentation                               | Done                 | –          | –                               |
| 1: Move scripts                                | Done                 | Done       | Passed, against the fake server |
| 2: Core and tabs                               | Done                 | Done       | Passed                          |
| 3: Overlays and modals                         | Done                 | None       | Passed                          |
| 4: Flashcards, NumberGame                      | Done                 | Done       | Passed                          |
| 5: ASA flow                                    | Done                 | Done       | Passed                          |
| Freestyle code wiring                          | Done                 | None       | Not run                         |
| Launch binding, shared back button             | Done                 | None       | Not run                         |
| Language dropdown and text fitting from `main` | Done                 | Done       | Not run                         |
| Task 6 from `main`                             | Done                 | Done       | Not run                         |
| `main` changes up to 2.5.5                     | Done                 | Done       | Not run                         |
| 6: Update the documentation                    | Done                 | –          | –                               |
| 7: Cutover                                     | Waiting for go-ahead | –          | –                               |

## Approach

The new system is built in `AppScene`, which older commits call `TESTING_SCENE`, with its scripts in
`Assets/Scripts/`. The scripts that only the old UI uses are in `Assets/Scripts/Legacy/`. The old and
new scripts compile side by side, and the old ones keep running in `MainScene`. Only one of the two
scenes is in the build, so check which one before building. Avoid feature work in the old scripts and
`MainScene` until cutover, or the changes must be copied across by hand.

### Rules during the migration

These apply on top of the [Coding Standards](CODING_STANDARDS.md), until cutover:

- **Location:** new scripts go in the folder of their namespace in `Assets/Scripts/`, never in
  `Legacy`.
- **Namespace:** each folder has its own namespace, listed in the
  [Coding Standards](CODING_STANDARDS.md#namespaces). The old scripts are in `SaySuomi.Legacy`, so a
  new script cannot pick up an old class such as `NetworkManager` by accident. Do not import
  `SaySuomi.Legacy` in a new script, because the names it shares with `SaySuomi.Managers` would
  become ambiguous.
- **Old classes that stay global:** the classes both UIs use, such as `SaveData`, `TextUtils` and
  `Secret`, have no namespace. Giving them one would mean changing the old scripts, so it waits until
  those are deleted.
- **Two copies of `Const`:** the new scripts use `SaySuomi.Utils.Const`, and the old ones use
  `SaySuomi.Legacy.Const`. The global classes above use the new one, so a change to a value that they
  read reaches both UIs.
- **User behaviour events:** these scripts are in `SaySuomi.UserBehaviour`, and their JSON writer is
  in `SaySuomi.Utils`, not `SaySuomi.Legacy`, because the new screens will use them.
- **Formatting:** run CSharpier from the folder that was changed, not the repository root, so the
  scripts in `Legacy` stay untouched.

## Stages

```mermaid
flowchart TD
    s0["0: Documentation"] --> s1["1: Move scripts, no behaviour change"]
    s1 --> s2["2: Core and tabs"]
    s2 --> s3["3: Overlays and app-wide modals"]
    s3 --> s4["4: Flashcards and NumberGame"]
    s4 --> s5["5: ASA flow"]
    s5 --> s6["6: Update the documentation"]
    s6 --> s7["7: Cutover, needs explicit go-ahead"]
```

Each stage ends with a Play mode check. When a button migrates, `ButtonWiring.Replace` turns
off its Inspector `OnClick` entries while the app runs, so they do not need clearing by hand.

## Hierarchy

Opening a `Screen` layer entry hides the tab root, which would also hide its children, so pushed
screens sit under `Screens`, not inside a tab root. `Navigator` logs an error naming any that
are. Popups moved from under their screens to `Modals`. The order is in
[Hierarchy](HIERARCHY.md#canvas).

`Manager/PopUpManager` has been deleted from `AppScene`.

### Tidy up later

These empty texts in `AppScene` are not used by any script. They are harmless, and can be
deleted by hand later:

- [ ] `PredictionText` under `FreestyleScreen`
- [ ] `TopText` under `NumberGameScreen/Header`

After cutover, rename the serialized fields that still have older names, such as a `GO` suffix or
"popup".

### Changes from `main` up to 2.5.5

`AppScene` was brought up to date with `MainScene` as of 2.5.5 (`bdd095a`). Objects that
`AppScene` had not changed took the `MainScene` values. Where both scenes had changed an
object, `AppScene` kept its own layout and only the intended change was carried over. Ported:

- Persian (`4cf439b`): texts use `RtlAwareText`, and the language list includes Persian.
- Larger hit areas on the smaller buttons (`f9ef5d3`), and the white Advanced background (`496ffff`).
- The `LanguageDropdown` prefab (`06c2edb`) on `AdvancedPracticeScreen`, `ASATaskListScreen` and
  `ASATaskScreen`. It replaces the copied dropdown, and its own `LanguageDropdown` component now
  does what `AdvancedPracticeScreen` did.
- Stop replay (`88231db`): `ReplayBar` became `StopReplayButton`, and `ASATaskScreen.replayBarGO`
  became `stopReplayButtonGO`.
- The info popup screenshots (`ab85843`), the wider answer boxes in the background form
  (`5472105`), and the profile podium and empty rank placeholders (`bdd095a`).
- Task 6 (`6889c94`): the button under `ASATaskListScreen`, the sixth entry in its Task Buttons,
  and the sixth entry in `ASATaskScreen`'s Tasks.

The back button fix from `e734191` needs no port, because `Navigator` hides the task screen
when results open.

## Stage 1 scene update

Copying a script gives it a new GUID, so `AppScene` has to point at the copies. A
one-off script rewrites two things in the scene file, which preserves every Inspector value:

- The old script GUIDs become the new ones (18 references).
- `m_TargetAssemblyTypeName` values become the new class names (48 references). Four of
  these are the tab buttons, which still name a `Navigation` class from before
  `NavigationBar`.

Commit `AppScene` first, because it is untracked and the rewrite could not otherwise
be undone.

Fields named after their own type, such as `ASAPanel ASAPanel`, would have lost their scene
value when renamed, so the copies carried `[FormerlySerializedAs]` until those fields moved to
code. `m_EditorClassIdentifier` values are left alone: scripts are matched by GUID, and Unity
rewrites these values when it saves the scene.

## Checks waiting on the backend

These need a server. Use the [fake server](../tools/fake-server/README.md) to check them during each stage,
then run them against the real backend before cutover, because the fake server cannot prove
what the real one sends:

- **Pronunciation:** a score appears in Freestyle and on a flashcard, including the warning icon.
- **Number game:** a result appears.
- **ASA:** onboarding creates a user, a send reaches results, and the loading title moves to
  completed. Repeat with a second task, and with task 6, which has no picture.
- **Profile:** opens with stats, retries after a failure, and reloads after a level change.
- **Survey:** appears on every 50th successful recording, and on every 200th graded flashcard.
- **Account deletion:** confirmed by the server, then the onboarding gate runs again.

## Class mapping

| Old                           | New                       | Layer    |
| ----------------------------- | ------------------------- | -------- |
| `MainPanel`                   | `FreestyleScreen`         | Screen   |
| `CardDeckPanel`               | `FlashcardsScreen`        | Screen   |
| `AdvancePanel` + `TaskPanel`  | `ASATaskListScreen`       | Tab root |
| `ProfilePanel`                | `ProgressScreen`          | Screen   |
| `SuperMemoPanel`              | `FlashcardSessionScreen`  | Screen   |
| `NumberGamePanel`             | `NumberGameScreen`        | Screen   |
| `ASAPanel`                    | `ASATaskScreen`           | Screen   |
| `FeedbackPanel`               | `ASAResultsScreen`        | Screen   |
| `ASAProfilePanel`             | `ASAProfileScreen`        | Tab root |
| `DetailScorePanel`            | `ScoreDetailModal`        | Modal    |
| `PhonemePanel`                | `PhonemeModal`            | Modal    |
| `InfoPanel`                   | `AboutScreen`             | Overlay  |
| `SurveyPopUpPanel`            | `SurveyModal`             | Modal    |
| `SecretPopUpPanel`            | `SecretModal`             | Modal    |
| `PopUpManager` + `PopUpPanel` | `InstructionModal`        | Modal    |
| `NavigationBar`               | `TabBar`                  | –        |
| `NetworkManager`              | `NetworkManager` (copy)   | –        |
| `AudioManager`                | `AudioManager` (copy)     | –        |
| `FeedbackAutoSend`            | `FeedbackAutoSend` (copy) | –        |

These scripts all move together because they depend on each other. For example, the old
`NetworkManager` holds fields typed to four panels, and several panels call
`NetworkManager.GetManager()`. `AudioManager` and `FeedbackAutoSend` move because their
code calls `NetworkManager`, and the copies must call the new one.

## NetworkManager UI removal

The copy's Inspector fields, UI types and screen references are gone, and the screens took
over that work. The new supporting classes are:

| Class                | Role                                                                           |
| -------------------- | ------------------------------------------------------------------------------ |
| `ServerError`        | Status code and server wording from a failed request                           |
| `ServerNotices`      | Localized request text, defined in code from the same table entries            |
| `BackgroundFormData` | Moved out of `AdvancedPracticeScreen` so `NetworkManager` needs no screen type |

See [Network responses](NAVIGATION.md#network-responses).

## Behaviour changes

- **Back:** one press closes exactly one layer. Today several handlers can fire together.
- **Tab roots:** back goes to Home, then exits the app. Today it does nothing.
- **New Task:** the old task screen no longer stays active under the task list. As a
  result, `ASATaskScreen.OnEnable` now runs for each task.
- **Back in the ASA flow:** back now works on the task list and profile, and closes their
  popups. It waits for requests in progress.
- **Back on results:** returns to the task list. It is ignored today.
- **Back while recording a task:** stops the recording, and the next press leaves. Today the
  press does nothing.
- **Popups:** draw below the tab bar with one shared dim. The profile's loading popup, which
  appeared to draw behind the profile during a level change, now draws above it.
- **Error banners on the task list:** sit about 75 units lower, matching the profile's.
- **Spinner:** rotates during a level change, because it now lives on the loading popup.
- **Consent and Background popups:** can be closed with back, except while the form is sending.
  Consent behaves like Refuse, and Background returns to the consent sheet.
- **Re-tapping a tab** on its root does nothing. Today it re-runs the panel's lifecycle.
- **Hidden screens:** a screen below a `Screen` layer entry is now disabled, so its
  `OnEnable` runs again on return. Today `CardDeckPanel` and others stay active.
- **Tab bar:** stays usable while a popup is open, and selecting a tab closes the popup. It is
  blocked only while a popup waits on the server.
- **First-run popup on Freestyle:** appears the first time Freestyle opens. Today Freestyle
  opens at cold start, where the popup appears to be hidden by `PopUpManager.Start`.
- **What's-new popup:** opens on Home and is saved in its own setting, `PREF_SEEN_VERSION`.
  Today it opens on Freestyle and shares `PREF_INS_MAIN` with the Freestyle instruction, so a
  new learner sees it only on a second visit. Existing learners see the current message once
  more.
- **Back button:** the flashcard session and NumberGame now show one, in the top-left of their
  headers. They had none, which left iPhone users only the tab bar.
- **Recording:** leaving Freestyle, a flashcard session or NumberGame cancels any recording,
  matching what `ASAPanel.OnDisable` already does.
- **Extra cards:** each deck has a button that adds up to 50 new cards, shown once today's new cards are
  done. It replaces the long press on a deck, which worked at any time.
- **Deck progress:** every step towards learning a card counts, with one decimal. It was the whole
  percentage of fully learned cards, which stayed at 0% for days.
- **Flashcard score details:** a button next to the Finnish text opens them once there is a score. Before,
  only the text could be tapped, and nothing showed that.
- **Flashcard session:** shows how many cards there are, an icon while a score is on its way, and a modal
  after the last card. Before, the screen closed without a word.
- **Flashcard audio:** only plays when the learner taps its button. The option to play it automatically is
  gone.
- **`OnDisable` timing:** runs when the transition ends, up to 250 ms after navigating.
- **Listeners:** Advanced's main buttons no longer stack listeners in `OnEnable`, so one Send
  tap posts the onboarding form once.
- **Profile retry:** after a failed profile request, retrying shows the spinner and hides the
  back button. Today the spinner stays hidden and the back button stays visible.
- **Level change:** the spinner now rotates while the level is sent and the profile reloads. Every
  message then follows the new level. Today a notice for the old level, such as too few learners to
  compare with, stays until the profile is opened again
  ([#28](https://github.com/Usin2705/CaptainA_unity/issues/28)).
- **Number game failure:** reports through its callback and logs an error, instead of throwing
  inside the coroutine. The learner sees the same message.
- **Language dropdown:** rebuilds each time Advanced is shown, including on return from a screen
  above it. Today `AdvancePanel` stays active under those screens, so it only rebuilds when the
  tab opens.

## Known gaps carried over

These match the old code and were left as they were:

- **Onboarding gate:** consent missing with the form marked complete has no branch, so the ASA
  button does nothing in that state.
- **Instruction popup:** one reusable popup with no queue, so the last caller wins.
- **Saved language:** only applied when a language dropdown is shown, on Advanced, the task list or
  a task, so after a restart the app uses the phone's language until then. If no language was ever picked, opening Advanced switches the app
  to English.

## Cutover

This happens only on explicit go-ahead:

1. Restore the real values in `Secret.cs`, which may still point at the fake server. Run the
   [backend checks](#checks-waiting-on-the-backend) against the real server, and test on an Android
   device, including back, recording, transitions and exiting the app.
2. Make `AppScene` the build scene, if it is not already.
3. Delete `MainScene`, `Assets/Scripts/Legacy/` and `Assets/Prefabs/Legacy/`. The new UI uses nothing
   in them. Delete `Assets/Resources/ScriptableObjects/Words/` too, because its assets need `SOword`
   and no script loads them. Remove
   `Const.FLASH_CARD_DICT` at the same time, because only the old copy of `Const` needs it. Then give
   the classes that are still global a namespace.
4. Remove what the other documents say about the old UI: the `Legacy` row and the note on classes
   without a namespace in [Coding Standards](CODING_STANDARDS.md#namespaces), and the mentions of
   `MainScene` and `Assets/Prefabs/Legacy` in [Wiring](WIRING.md#shared-prefabs).
5. Open a GitHub issue for each [known gap](#known-gaps-carried-over) that still applies, then delete
   this file and its link in the main README.
