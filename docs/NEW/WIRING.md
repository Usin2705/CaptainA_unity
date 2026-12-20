# UI Wiring

How screens connect to their UI, and how to add a new one. Scene objects are assigned in the
Inspector, and behaviour such as button clicks is wired in code.

For naming, member order and Inspector layout, see [Coding Standards](CODING_STANDARDS.md).

## Rules

| Need                        | Do this                                                                                                          |
| --------------------------- | ---------------------------------------------------------------------------------------------------------------- |
| Child object or component   | A `[SerializeField]` field, assigned in the Inspector                                                            |
| Button click                | `ButtonWiring.Replace(button, Handler)` once, in `Bind`                                                          |
| Back control                | Your own button calling `Navigator.Back`, or override `ShowsBackButton` to get the shared one                    |
| Localized text              | `new LocalizedString(table, key)`                                                                                |
| Another screen              | Ask `Navigator` by type. Never hold a reference to a screen.                                                     |
| Screen layer                | Override `Layer`                                                                                                 |
| Object outside the screen   | Give it a class, and ask `Navigator` for it or look for it with `GetComponentInChildren`                         |
| Value carried by an object  | A component holding the value, such as `OptionRow` or `FlashcardDeck`. Never read it from the object's name.     |
| Popup with no logic         | `ModalScreen.Attach(popupGO, dismissible)` from the owning screen                                                |
| Popup waiting on the server | A `LoadingModal` component on the popup, with its `icon` assigned, which it spins                                |
| Reset on closing a popup    | `modal.OnDiscard`, which a tap on the dim skips while text is typed                                              |
| Rating with a comment       | The `FeedbackQuestion` prefab. Its `Changed` event updates whether the send button can be pressed                |
| Modal with one rating       | A `FeedbackModal` component on the modal, held in a field, because several screens have one. Open it with `Show` |
| Durations and constants     | Constants in code                                                                                                |

A serialized reference keeps working when its object is renamed or moved.

**Wire buttons in `Bind`, not `OnEnable`.** `OnEnable` runs every time a screen reopens, and a
repeated `AddListener` makes one tap run its handler several times.

`Navigator` calls `Bind` once for every screen at launch, while most are inactive. Only connect
events there. Anything that depends on the screen being open belongs in `OnEnable`.

`ButtonWiring.Replace` also switches off any Inspector `OnClick` entries while the app runs,
so a migrated button cannot fire twice and its entries do not have to be cleared by hand.

## What stays in the Inspector

- Script components on screen roots and on the tab bar
- Prefab references, such as `ListItemPanel` and `ListDetailPanel`
- Every screen's and modal's references to its objects
- `ASATaskScreen.tasks`, because it holds sprites
- `AudioManager.recordNotif`, because it is an audio clip
- `TabButton`: its screen and its two icons
- `FlashcardDeck`: its deck file name, whether it is the secret deck, and its text and
  progress bar
- `OptionRow` and `RatingOption`: the value a toggle sends to the server
- `ModalDim`: its colour and transparency, on its `Image`, which also needs Raycast Target on, so that
  it blocks taps below and a tap on it goes back
- Layout and visual values on UI components

`NetworkManager` needs nothing assigned, because it contains no UI.

## Renaming and moving

| Change                                 | Effect                                                     |
| -------------------------------------- | ---------------------------------------------------------- |
| Rename or move anything in the scene   | Safe: references and classes do not depend on names        |
| Delete an object a field points to     | Logged at launch as an unassigned field                    |
| Rename a child inside a runtime prefab | Breaks its `transform.Find`, because those are still paths |

`MissingReferences` logs an error naming the class and the field for any that is empty. It runs
for every screen at launch, so the error appears in every Play session, even if that screen is
never opened.

## Hierarchy

Sibling order sets draw order, so this order keeps tabs below overlays and modals, and the tab bar
above everything, the dim included:

```text
Canvas
├── Tabs       HomeScreen, PracticeScreen, ASATaskListScreen, ASAProfileScreen
├── Screens    FreestyleScreen, FlashcardsScreen, FlashcardSessionScreen, NumberGameScreen,
│              ASATaskScreen, ASAResultsScreen, ProgressScreen
├── Overlays   ScoreDetailScreen, PhonemeScreen, AboutScreen
├── Modals     ModalDim, then every popup
└── TabBar     Home, Practice, Advanced, Profile
```

Overlays and popups therefore draw under the tab bar, so keep anything that must stay visible
out of the bottom of the screen.

`Tabs`, `Screens`, `Overlays` and `Modals` are plain groups that only hold other objects. Each
must stay active, and its `RectTransform` must stretch to fill the Canvas, or the screens inside
it are hidden or sized wrongly.

Each screen root and app-wide modal is named after its class.

`Navigator`, `ModalHost` and each screen's nested Canvas are all created
from code, so they do not appear in the scene.

Every popup goes directly under `Modals`, never under a screen or in a group inside `Modals`.
`ModalHost` only orders a popup among its siblings, so one in a group could draw over a newer
popup. Popups used by one screen start with that screen's name, such as `ASAProfileSettingsModal`.

## Shared prefabs

Use these from `Assets/Prefabs` rather than copying an existing object, so that a change to a
prefab reaches every screen:

| Prefab            | Folder       | Use it for                                                       |
| ----------------- | ------------ | ---------------------------------------------------------------- |
| `PrimaryButton`   | `Buttons`    | The main action of a screen or popup                             |
| `SecondaryButton` | `Buttons`    | Any other action                                                 |
| `DangerButton`    | `Buttons`    | Deleting something                                               |
| `TaskButton`      | `Buttons`    | A wide button in a list, such as the ASA tasks                   |
| `BackButton`      | `Buttons`    | The round back arrow, top-left on a `Screen` layer entry         |
| `CloseButton`     | `Buttons`    | The round X, top-right on an overlay. A variant of `BackButton`. |
| `TopPanel`        | `Navigation` | The coloured top of a screen. Only its title and colours change. |
| `ModalCard`       | `Modals`     | Every popup. See [Popup structure](#popup-structure).            |
| `OptionRow`       | `Modals`     | One answer in a form. It grows when its text wraps.              |
| `ScoreCard`       | `Cards`      | One score with its stars                                         |
| `FlashcardDeck`   | `Cards`      | One deck in the deck list                                        |

`SecondaryButton`, `DangerButton` and `TaskButton` are variants of `PrimaryButton`, so its shape
and text size are changed in one place. `MainScene` uses `LanguageDropdown`, `ListItemPanel` and
`ListDetailPanel` too, so a change to one of those also changes the old UI.

`Assets/Prefabs/Legacy` holds the prefabs that the new UI does not use. Delete it together with
`MainScene`.

### Popup structure

```text
ExampleModal   An instance of ModalCard
├── Header     BackButton. Removed from popups without one.
├── Content    Texts and fields, one below the other
└── Actions    Buttons, side by side. Removed from popups without any.
```

The card grows with its content, so do not give a popup a height. `ASABackgroundModal` is the
exception: it has a fixed height, and its form scrolls.

### Text and colours

| Size | Use it for                                                |
| ---- | --------------------------------------------------------- |
| 24   | Small print                                               |
| 28   | Body text and buttons                                     |
| 34   | Titles of cards and popups                                |
| 44   | The prompt and the sentence in Freestyle                  |
| 66   | Screen titles. `TopPanel` shrinks a long one, down to 44. |

| Colour    | Use it for                                    |
| --------- | --------------------------------------------- |
| `#1A59F2` | Main buttons, links and highlighted text      |
| `#DCE4F8` | Secondary and disabled buttons                |
| `#212325` | Text                                          |
| `#4A505F` | Less important text                           |
| `#838EAA` | Placeholders and the text of disabled buttons |
| `#C82C2C` | Errors and `DangerButton`                     |

### Status bar

The app draws behind the status bar and the camera cutout. Add `SafeAreaTop` to anything close to
the top of a screen, and set its `Fit`:

| Fit      | What moves           | Use it for                          |
| -------- | -------------------- | ----------------------------------- |
| `Move`   | The whole object     | Buttons, and what follows a header  |
| `Grow`   | Only the bottom edge | A header whose colour fills the top |
| `Shrink` | Only the top edge    | A list that fills the space below   |

Set `Spare Space` to the free space above the object, so that it only moves when the status bar is
taller than that. The screens that use `TopPanel` do not need this.

## Finding objects

| Object                                  | Found by                                                              |
| --------------------------------------- | --------------------------------------------------------------------- |
| Screens and app-wide modals             | Class, through `Navigator`                                            |
| Tab buttons                             | `TabButton`, in hierarchy order, so adding a tab needs no code change |
| Objects inside a screen or modal        | `[SerializeField]` fields, checked at launch                          |
| Children of a prefab created at runtime | `transform.Find` on the new instance, because it is not in the scene  |

## Adding a screen

1. Create the GameObject under `Screens` for a `Screen` layer entry, or under `Overlays` for an
   overlay, and leave it inactive. Name it after its class.
2. Add a class and attach it to the root:

   ```csharp
   using SaySuomi.Navigation;
   using TMPro;
   using UnityEngine;
   using UnityEngine.UI;

   namespace SaySuomi.Screens
   {
       public class ExampleScreen : AppScreen
       {
           [SerializeField]
           private TextMeshProUGUI titleText;

           [SerializeField]
           private Button closeButton;

           // Omit this for the default Screen layer.
           public override ScreenLayer Layer => ScreenLayer.Overlay;

           protected override void Bind()
           {
               ButtonWiring.Replace(closeButton, () => Navigator.GetManager().Back());
           }

           public void Show(string title)
           {
               titleText.text = title;
           }
       }
   }
   ```

3. Assign its fields in the Inspector.

4. Open it from the caller:

   ```csharp
   Navigator.GetManager().Push<ExampleScreen>().Show("Hello");
   ```

5. Add it to [Screens](SCREENS.md).

There is no Escape handling or registration to add. `Navigator` finds the screen and
handles back.

## Stopping work when a screen closes

Put cleanup in `OnDisable`, which runs on every way of leaving a screen, including tab
changes. Any screen that records audio must cancel the recording there. If a back press
should do something other than close the screen, override `HandleBack` and return true.

## Recording audio

`AudioManager.StartRecording` calls `onFailed` when there is no microphone, or when it disappears
during the recording. `FinishRecording` returns false when nothing was captured. In both cases, go
back to the record button, and do not send the audio or offer a replay.
