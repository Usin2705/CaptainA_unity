# Scene Hierarchy

Where objects go in `AppScene`, and what to call them. For connecting them to code, see
[Wiring](WIRING.md).

## Top level

```text
AppScene
├── MainCamera
├── EventSystem
├── Canvas       All of the UI
└── Manager      AudioManager, NetworkManager, NotificationManager
```

`Navigator`, `ModalHost` and each screen's nested Canvas are all created from code, so they do not
appear in the scene.

## Canvas

Sibling order sets draw order, so this order keeps tabs below overlays and modals, and the tab bar
above everything, the dim included:

```text
Canvas
├── Tabs       HomeScreen, PracticeScreen, ASATaskListScreen, ASAProfileScreen
├── Screens    FreestyleScreen, FlashcardsScreen, FlashcardSessionScreen, NumberGameScreen,
│              ASATaskScreen, ASAResultsScreen, ProgressScreen
├── Overlays   AboutScreen
├── Modals     ModalDim, then every modal
└── TabBar     Home, Practice, Advanced, Profile
```

- **Groups:** `Tabs`, `Screens`, `Overlays` and `Modals` only hold other objects. Each must stay
  active, and its `RectTransform` must stretch to fill the Canvas, or the screens inside it are
  hidden or sized wrongly.
- **Active objects:** leave every screen and modal inactive, except `HomeScreen`. `Navigator` shows
  them when needed. See [Startup and scenes](NAVIGATION.md#startup-and-scenes).
- **Tab bar:** overlays and modals draw under it, so keep anything that must stay visible out of the
  bottom of the screen.
- **Modals:** each goes directly under `Modals`, never under a screen or in a group inside `Modals`.
  `ModalHost` only orders a modal among its siblings, so one in a group could draw over a newer modal.

## Inside a screen

```text
ExampleScreen
├── ScrollView    The content. On a tab root, the screen itself scrolls, so this is just Viewport.
├── TopPanel      After the content, so that the content scrolls underneath it
└── BackButton    Last, so that nothing covers it. CloseButton on an overlay.
```

`FreestyleScreen` does not scroll, so its content is `Content`, which holds `InputPanel` and
`ResultPanel`. `CollapsibleTopPanel` on its `TopPanel` moves `Content` when the panel shrinks.

`ASATaskScreen` uses a plain `Header` instead of `TopPanel`. It can come first, because nothing scrolls
underneath it.

## Inside a modal

```text
ExampleModal   An instance of ModalCard
├── Header     BackButton. Removed from modals without one.
├── Content    Texts and fields, one below the other
└── Actions    Buttons, side by side. Removed from modals without any.
```

The card grows with its content, so do not give a modal a height. `ASABackgroundModal` is the
exception: it has a fixed height, and its form scrolls.

`ASATaskSendingModal` is not a `ModalCard` itself, because it shows two of them.

## Naming

| Object                              | Rule                                            | Example                                          |
| ----------------------------------- | ----------------------------------------------- | ------------------------------------------------ |
| Screen, or modal with its own class | Its class name                                  | `FlashcardsScreen`, `ASAConsentModal`            |
| Modal with a shared class or none   | Starts with the name of the screen that uses it | `ASAProfileFeedbackModal`, `ASAResultsInfoModal` |
| Anything inside them                | PascalCase, ending in what it is                | `RecordButton`, `ErrorText`                      |
| Object that groups others           | What it holds, or its place on screen           | `QualityBar`, `Content`, `TopPanel`              |
| Unity's default names               | Replaced, without spaces or numbers             | `ScrollView`, not `Scroll View (1)`              |

Do not add a `GO` suffix, because everything in the hierarchy is a GameObject. Some older objects do
not follow these rules yet. Renaming an object in the scene is safe, but renaming one inside a prefab
created at runtime may not be: see [Renaming and moving](WIRING.md#renaming-and-moving).

## General advice

- Keep nesting shallow, especially with layout groups, because a deep UI costs more to update.
- Use a [shared prefab](WIRING.md#shared-prefabs) rather than copying an existing object.
- Keep the scale of a group at 1, so that what it holds is not resized.
