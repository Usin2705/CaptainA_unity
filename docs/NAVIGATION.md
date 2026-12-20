# Screen Navigation

How the app moves between screens, overlays and modals.

Related: [Screens](SCREENS.md), [Transitions](TRANSITIONS.md), [Wiring](WIRING.md),
[Hierarchy](HIERARCHY.md), [Coding Standards](CODING_STANDARDS.md).

## Overview

One class, `Navigator`, owns all navigation. Screens never switch each other on or off:
they ask `Navigator` to open a screen by type, and it handles history, back, visibility
and animation. Code lives under `Assets/Scripts/` in the `Navigation`, `Screens`,
`Modals`, `Transitions`, `Visuals`, `Managers`, `Networking`, `Storage`, `Performance` and
`Diagnostics` folders, each with [its own namespace](CODING_STANDARDS.md#namespaces). The classes
below are in `SaySuomi.Navigation`, apart from `LoadingModal` in `SaySuomi.Modals`,
`ScreenTransitions` and `TransitionRunner` in `SaySuomi.Transitions`, and `DisabledLabelTint`,
`EdgeFade`, `PopIn` and `Spin` in `SaySuomi.Visuals`.

| Class               | Role                                                                            |
| ------------------- | ------------------------------------------------------------------------------- |
| `Navigator`         | Owns the stack, the current tab and back handling. Created at launch.           |
| `AppScreen`         | Base class for every screen. Declares its layer and back behaviour.             |
| `ModalScreen`       | `AppScreen` for modals. Adds `Attach`, `Dismissible`, `OnBack` and `OnDiscard`. |
| `LoadingModal`      | `ModalScreen` for modals waiting on the server. Spins `LoadingIcon`.            |
| `ModalHost`         | Presents modals: the shared dim and the modal animations.                       |
| `ScreenTransitions` | The animation curves and durations.                                             |
| `TransitionRunner`  | Plays one animation at a time, and always reaches its end state.                |
| `TabBar`            | Tab buttons and icons. Follows `TabChanged`.                                    |
| `ButtonWiring`      | Connects buttons in code and switches off their Inspector entries.              |
| `DisabledLabelTint` | Recolours a button's label while the button is disabled.                        |
| `EdgeFade`          | Fades out the top or bottom edge of a scroll view.                              |
| `PopIn`             | Grows an object into view each time it is shown.                                |
| `Spin`              | Turns an icon while the app waits for the server.                               |
| `ScreenBackButton`  | Adds a back button to screens that have none. See [Back](#back).                |
| `SafeAreaTop`       | Keeps a header clear of the status bar. See [Wiring](WIRING.md#status-bar).     |
| `ScrollToTopOnOpen` | Starts every scroll view at the top. `AppScreen` adds it.                       |

## Layers

Each screen declares its layer in code by overriding `Layer`. Draw order comes from sibling
order under the root Canvas, so a higher layer always covers a lower one. The tab bar draws above
every layer, so it is never covered: see [Tabs](#tabs).

| Layer     | Examples                      | The screen below                                  |
| --------- | ----------------------------- | ------------------------------------------------- |
| `Screen`  | Task list, flashcard session  | Hidden, and refreshed by its `OnEnable` on return |
| `Overlay` | About                         | Stays active, so its state stays in place         |
| Modal     | Score detail, survey, consent | Stays active, behind the shared dim               |

Screens are hidden with `SetActive`, not by disabling their Canvas. They rely on
`OnEnable` and `OnDisable` to load data, cancel recordings and remove listeners.

Every scroll view starts at the top each time its screen or modal is shown, including when back
reveals a hidden screen. One that stayed active under an overlay or a modal keeps its place.

## The stack

The current tab root is always at the bottom. Everything opened from it sits above, and
the top entry receives back presses.

```mermaid
flowchart BT
    root["Tab root: PracticeScreen"]
    decks["Screen: FlashcardsScreen"]
    session["Screen: FlashcardSessionScreen"]
    detail["Modal: ScoreDetailModal"]
    phoneme["Modal: PhonemeModal (top, receives back)"]
    root --> decks --> session --> detail --> phoneme
```

In this example, `PracticeScreen` and `FlashcardsScreen` are hidden because a `Screen` layer entry
covers them.
`FlashcardSessionScreen` and `ScoreDetailModal` stay active under the modals above them.

## API

```csharp
public event Action<AppScreen> TabChanged;

// Returns the screen so the caller can give it data, or null if it redirected.
public T Push<T>()
    where T : AppScreen;

public T Open<T>()
    where T : ModalScreen;

// For modals with no class of their own.
public void Open(ModalScreen modal);

// The only Escape handler in the app.
public void Back();

public void PopTo<T>()
    where T : AppScreen;

public void PopToRoot();

// Clears the stack. Does nothing when already on the root of that tab.
public void SelectTab(AppScreen tabRoot);

// SelectTab with the Home tab.
public void GoHome();

// SelectTab, then Push, in one slide. The tab root stays hidden until back reveals it.
public T PushOnTab<T>(AppScreen tabRoot)
    where T : AppScreen;

public bool IsOpen(AppScreen screen);

public T Get<T>()
    where T : AppScreen;
```

Data passes through typed methods on the returned screen, so there is no generic
arguments object:

```csharp
Navigator.GetManager().Push<ASATaskScreen>().DisplayTask(task);
```

The screen is active by the time `Push` returns, so its `OnEnable` has already run when
`DisplayTask` is called. Check for null before calling it on a screen that can
[redirect](#screens-that-cannot-be-used-yet).

## Opening a screen

```mermaid
flowchart TD
    start["Push is called"] --> running{"Transition running?"}
    running -- Yes --> snap["Snap it to its end state"]
    running -- No --> redirect{"Does RedirectTarget name a tab root?"}
    snap --> redirect
    redirect -- Yes --> select["Select that tab instead, and return null"]
    redirect -- No --> activate["Add the new screen to the stack and activate it"]
    activate --> returned["Return the screen to the caller"]
    returned --> wait["Wait one frame"]
    wait --> animate["Animate, with input blocked on both screens"]
    animate --> layer{"Is the new screen on the Screen layer?"}
    layer -- Yes --> hide["Hide everything below it"]
    layer -- No --> keep["Keep the screen below active"]
    hide --> finish["Restore position, scale and alpha, then allow input"]
    keep --> finish
```

## Screens that cannot be used yet

A screen that needs something done first overrides `RedirectTarget` to return the tab root to show
instead, and null once it can be used. `Navigator` checks it in `Push` and `PushOnTab`, and before
back reveals the screen, then selects that tab rather than showing the screen. The task and results
screens use this to send a learner without both onboarding forms to the task list, which opens them.

A screen cannot do this from its own `OnEnable`, because `Push` is still opening it then.

Selecting a tab whose root already shows does not run the root's `OnEnable` again, so `Navigator`
calls the root's `OnReselected` instead, after closing what was open above it. A root re-checks there
whatever its `OnEnable` guards. The tab bar can be tapped while a modal is open, and selecting the
tab closes it. The task list therefore reopens a missing onboarding form, and the profile reopens its
Profile not available modal.

## Back

Only `Navigator` reads Escape, which is how Unity reports the Android back button. One
press therefore acts on exactly one layer.

```mermaid
flowchart TD
    press["Back pressed"] --> blocked{"Is the top entry a non-dismissible modal?"}
    blocked -- Yes --> ignored["Stop: ignore the press"]
    blocked -- No --> handled{"Does the top entry's HandleBack return true?"}
    handled -- Yes --> consumed["Stop: the screen handled it"]
    handled -- No --> root{"Is the top entry a tab root?"}
    root -- No --> pop["Pop the top entry"]
    root -- Yes --> home{"Is the tab Home?"}
    home -- No --> select["Select the Home tab"]
    home -- Yes --> quit["Application.Quit"]
```

Override `HandleBack` only when a screen must do something other than close. For example,
`ASATaskScreen` stops a running recording and returns true, so the first press stops the
recording and the next one leaves. `ASAResultsScreen` returns to the task list rather than the
task it covers.

`Application.Quit` does nothing in the Editor, so exiting has to be tested on a device.

iPhones have no back key, so every screen needs a visible way back: a back arrow on the left, or on
an overlay an X on the right, because it closes over a screen that stayed open. Both call `Back`.

A screen with no back
control of its own overrides `ShowsBackButton` to return true. At launch, `Navigator` adds a copy
of the task screen's back button to the top-left of its header, which calls `Back`, and moves it
below a tall status bar. Only NumberGame uses this.

## Tabs

`SelectTab` clears the stack, then shows the chosen tab root. Returning to a tab therefore
always lands on its root. Selecting the tab whose root is already showing only closes what is
open above it, then calls the root's `OnReselected`.

The tab bar draws above everything, the dim included, so a tab can be tapped while an overlay or
modal is open, and selecting it closes them. Modals closed this way skip `OnBack` and `OnDiscard`.
`SelectTab` does nothing while the top modal is not dismissible, because that modal is waiting on
the server and the response expects it to still be open. The profile's loading modal, for example,
calls `Back` to close itself, which with nothing open on Home would quit the app.

The new tab slides in from the side its button is on, so `TabBar` passes its tab order to
`Navigator`. Selecting the current tab from a screen above its root slides back to the root.

To open a screen that belongs to another tab, as the Home feature buttons do for Practice, use
`PushOnTab`. Calling `SelectTab` and then `Push` would cut the tab slide short, because `Push`
snaps any running transition to its end. `PushOnTab` instead slides straight from what shows now
to the new screen, and moves the tab bar to the new tab. It falls back to `SelectTab` and `Push`
when that tab is already current, or when the screen is an overlay, because both need the tab
root showing.

`TabBar` updates from `TabChanged` rather than from its own button clicks, so its icons
stay correct when back selects Home.

## Modals

`Navigator` keeps modals on the same stack as everything else, so back order stays in one
place. `ModalHost`, which `Navigator` adds to its own object, only handles how they are
presented:

- It puts the newest modal on top, then keeps the scene's one `ModalDim` directly below that
  modal. The dim blocks input to everything beneath it. The tab bar draws above it, so it stays
  usable: see [Tabs](#tabs).
- It runs the modal open and close animations.

Every modal lives under `Canvas/Modals`, which draws after everything except the tab bar. A
screen that opens one holds a reference to it, so a modal can be used from any screen.

A tap on the dim counts as back, so it follows the same rules: a non-dismissible modal ignores it,
`OnBack` can keep the modal open, and otherwise the modal closes. The tap is ignored while a modal
animates, because the dim stays up during the close animation, and a second tap would otherwise go
back on the screen below, which quits the app on the home tab. A modal's panel needs a Raycast Target
`Image`, or taps on it pass through to the dim and close the modal.

`ModalScreen.OnDiscard` clears a modal's form when back closes it, and records a decline where the
modal counts one. A tap on the dim skips it while
any input field in the modal has text, so what was typed is still there when the modal next opens.
The modal's own back button and the back key still discard. Selecting a tab closes a modal without
discarding. `ASAResultsScreen` also clears its form
when it opens, because a comment kept from one result must not be sent with the next.

`ModalScreen.OnBack` runs whenever back closes a modal, including from its own back button if
that calls `Navigator.Back`. It is the place for what must happen on every close. Return true from
it to keep the modal open.

`Dismissible` is false while a loading modal is waiting on the server, then true once it
shows an error, so back can leave a failed request but not one in progress.

## Startup and scenes

`Navigator` creates itself with `[RuntimeInitializeOnLoadMethod]`, as `UserEventManager`
does, and finds every `AppScreen` in the scene, including inactive ones. It calls `Bind` on each
one, then hides the other tab roots and shows Home with no animation.

Because of this, an unassigned field appears in the Console in every Play session, even for a
screen that is never opened. If a screen's `Bind` fails, the rest are still set up and all failures are
logged together, and the app still opens.

Leave tab roots other than Home inactive in the scene. `Navigator` runs after scene
objects are enabled, so an active root's `OnEnable` would already have run. For Advanced and
Profile, that would try to open their modals before `Navigator` exists.

The old `PopUpManager` must not be in the scene, because its `Start` would hide the instruction
modal while it is open.

That launch hook runs in every scene. If a scene has no `AppScreen`, `Navigator` removes
itself and does nothing, so scenes using the old panels are unaffected.

## Opening modals from `OnEnable`

A screen's `OnEnable` can open a modal, as `ProgressScreen` does for its first-time
instruction. `Push` and `Open` add an entry to the stack before activating it, so the modal
lands above the screen that opened it.

A modal must not do this, because it is still opening itself and would cover the new one. Open the
second modal after `Open` returns, as `PhonemeModal.Show` does.

`InstructionModal.Show` does nothing if `Navigator` does not exist yet, which happens when a
screen is active in the scene. `Navigator` then re-enables the home tab once it is ready, so
that `OnEnable` runs again and the modal opens.

## Network responses

`NetworkManager` contains no UI: no Inspector fields, UI types or references to screens. It
sends requests, stores results, and reports back through callbacks. The requesting screen
then updates its own UI and decides where to go.

| Request              | Callback receives | Handled by                          |
| -------------------- | ----------------- | ----------------------------------- |
| `CreateUser`         | `bool`            | `ASAOnboarding`                     |
| `DeleteUser`         | `bool`            | `ASAProfileDeleteConfirmModal`      |
| `FetchProfile`       | `bool`            | `ASAProfileScreen`                  |
| `SetLevel`           | `bool`            | `ASAProfileScreen`                  |
| `SendFeedback`       | `bool`, optional  | `FeedbackModal`, `FeedbackAutoSend` |
| `AssessSpeech`       | `bool`            | `ASATaskScreen`                     |
| `ScorePronunciation` | `bool`            | Freestyle, flashcard session        |
| `ScoreNumber`        | `bool`            | `NumberGameScreen`                  |

After a failure, read `LastError` in the callback. These classes support `NetworkManager`:

| Class                | Folder       | Role                                                                                         |
| -------------------- | ------------ | -------------------------------------------------------------------------------------------- |
| `ServerRequests`     | `Networking` | Builds each request: URL, method, headers and body                                           |
| `ServerError`        | `Networking` | Why a request failed, with English text for the learner                                      |
| `AssessmentResult`   | `Networking` | The ASA server's scores and labels                                                           |
| `ProfileResult`      | `Networking` | The level and the comparison with other learners                                             |
| `BackgroundFormData` | `Networking` | The background form's answers                                                                |
| `ASAUser`            | `Storage`    | The user's guid, consent and progress on this device                                         |
| `PendingDeletion`    | `Storage`    | A deletion to retry at launch until the server confirms it                                   |
| `SurveyTrigger`      | `Storage`    | Counts recordings and graded flashcards, and raises `Due` when it is time to show the survey |

- **Results:** read `Pronunciation`, `Assessment` or `Profile` from the callback. `Profile` is null
  until it is fetched, and again after a level change or a deletion, so an old one is never shown.
- **Localized errors:** `ServerNotices.Show(label, LastError)` picks the message for a
  `ServerError`, using table entries defined in code.
- **Surveys:** `SurveyTrigger.Due` fires when a recording or a graded flashcard reaches the survey threshold,
  and `Navigator` opens `SurveyModal`.
- **Level changes:** check `CanSetLevel` before showing progress. A build with a blank
  `Secret.cs` has no endpoint, so nothing is sent.

A coroutine runs on whichever object started it and stops if that object is disabled. A
request that must outlive a screen runs on `NetworkManager` instead: `FeedbackModal`, because it closes when the answer is sent, `FeedbackAutoSend`, because
the task screen hides behind Results, and the profile's reload and level change, so that the
reply is handled even if the screen is switched off.
