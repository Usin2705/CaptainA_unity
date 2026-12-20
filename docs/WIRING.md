# UI Wiring

How screens connect to their UI, and how to add a new one. Scene objects are assigned in the
Inspector, and behaviour such as button clicks is wired in code.

For naming, member order and Inspector layout, see [Coding Standards](CODING_STANDARDS.md). For where
objects go in the scene, see [Hierarchy](HIERARCHY.md).

## Rules

| Need                        | Do this                                                                                                          |
| --------------------------- | ---------------------------------------------------------------------------------------------------------------- |
| Child object or component   | A `[SerializeField]` field, assigned in the Inspector                                                            |
| Button click                | `ButtonWiring.Replace(button, Handler)` once, in `Bind`                                                          |
| Back control                | The `BackButton` prefab, calling `Navigator.Back`                                                                |
| Localized text              | `new LocalizedString(table, key)`                                                                                |
| Another screen              | Ask `Navigator` by type. Never hold a reference to a screen.                                                     |
| Screen layer                | Override `Layer`                                                                                                 |
| Object outside the screen   | Give it a class, and ask `Navigator` for it or look for it with `GetComponentInChildren`                         |
| Value carried by an object  | A component holding the value, such as `OptionRow` or `FlashcardDeck`. Never read it from the object's name.     |
| Modal with no logic         | `ModalScreen.Attach(modalGO, dismissible)` from the owning screen                                                |
| Modal waiting on the server | A `LoadingModal` component on the modal, with its `icon` assigned, which it spins                                |
| Reset on closing a modal    | `modal.OnDiscard`, which a tap on the dim skips while text is typed                                              |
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
- Prefab references, such as `PhonemeCard` and `FlashcardDeck`
- Every screen's and modal's references to its objects
- `ASATaskScreen.tasks`, because it holds sprites
- `AudioManager.recordNotif`, because it is an audio clip
- `TabButton`: its screen and its two icons
- `FlashcardDeck`: its deck file name, whether it is the secret deck, and its texts,
  progress bar and buttons. `StudyDeck` loads the deck, counts what is left for today and queues it
- `OptionRow` and `RatingOption`: the value a toggle sends to the server
- `DifficultyButton`: its difficulty, and its colours while selected
- `GradeButton`: its grade, and the text that shows when the card comes back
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

## Shared prefabs

Use these from `Assets/Prefabs` rather than copying an existing object, so that a change to a
prefab reaches every screen:

| Prefab             | Folder       | Use it for                                                                                    |
| ------------------ | ------------ | --------------------------------------------------------------------------------------------- |
| `PrimaryButton`    | `Buttons`    | The main action of a screen or modal                                                          |
| `SecondaryButton`  | `Buttons`    | Any other action                                                                              |
| `DangerButton`     | `Buttons`    | Deleting something                                                                            |
| `TaskButton`       | `Buttons`    | A wide button in a list, such as the ASA tasks                                                |
| `DifficultyButton` | `Buttons`    | One difficulty of the number game. Blue while selected.                                       |
| `Recorder`         | `Buttons`    | The record button, and the countdown with its stop button                                     |
| `BackButton`       | `Buttons`    | The round back arrow, top-left on a `Screen` layer entry                                      |
| `CloseButton`      | `Buttons`    | The round X, top-right on an overlay. A variant of `BackButton`.                              |
| `TopPanel`         | `Navigation` | The coloured top of a screen. Only its title and colours change, and its height in Freestyle. |
| `ModalCard`        | `Modals`     | Every modal. See [Hierarchy](HIERARCHY.md#inside-a-modal).                                    |
| `OptionRow`        | `Modals`     | One answer in a form. It grows when its text wraps.                                           |
| `ScoreCard`        | `Cards`      | One score with its stars                                                                      |
| `FlashcardDeck`    | `Cards`      | One deck in the deck list                                                                     |
| `PhonemeCard`      | `Cards`      | One sound to improve, in the score details                                                    |
| `PhonemeScoreCard` | `Cards`      | One sound and its average score, in Progress                                                  |

`SecondaryButton`, `DangerButton` and `TaskButton` are variants of `PrimaryButton`, so its shape
and text size are changed in one place. `MainScene` uses `LanguageDropdown` too, so a change to
it also changes the old UI. `ListItemPanel` and `ListDetailPanel` are only used by the old UI.

`Assets/Prefabs/Legacy` holds the prefabs that the new UI does not use. Delete it together with
`MainScene`.

### Text and colours

| Size | Use it for                                                |
| ---- | --------------------------------------------------------- |
| 24   | Small print                                               |
| 28   | Body text and buttons                                     |
| 34   | Titles of cards and modals                                |
| 44   | The prompt and the sentence in Freestyle                  |
| 66   | Screen titles. `TopPanel` shrinks a long one, down to 44. |

| Colour    | Use it for                                |
| --------- | ----------------------------------------- |
| `#1A59F2` | Main buttons, links and highlighted text  |
| `#DCE4F8` | Secondary and disabled buttons            |
| `#212325` | Text                                      |
| `#4A505F` | Less important text and placeholders      |
| `#838EAA` | The text of disabled buttons              |
| `#F7F5F5` | Screens, and text fields on a white modal |
| `#C82C2C` | Errors, `DangerButton` and low scores     |
| `#FFB31A` | Average scores and warning icons          |
| `#FFDA81` | The background of a warning               |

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

Use one [RecordingControl](../Assets/Scripts/Screens/RecordingControl.cs) per screen rather than calling
`AudioManager.StartRecording`. It swaps the record button for the countdown, which starts once the
microphone runs, and brings the button back when a recording fails.

1. Add the `Recorder` prefab to the screen, and create the control with it in `Bind`.
2. Call `Begin` from the record button, `Stop` from the stop button, `Tick` from `Update`, and `Cancel`
   from `OnDisable`. Also call `Cancel` when the text to read changes during a recording.
3. In `onRecorded`, use the audio, then call `ShowRecordButton` when the learner may record again.
   To offer a replay, save the recording and load it with `AudioManager.LoadReplay`. Keep the clip in
   the screen, and show the replay button only when the clip is not null.
4. In `onFailed`, hide the replay. There is no microphone, or nothing was captured, so the only audio
   left is from the previous attempt.

The server can answer after the learner has moved on or recorded again, so check that the answer is
still for the latest recording before showing a score. Pass that score to `ScoreDetailModal.Show`,
because `NetworkManager.Pronunciation` may already hold a newer one.
