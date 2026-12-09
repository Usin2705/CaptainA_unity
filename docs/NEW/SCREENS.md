# Screens

Every screen and modal in the app, and how they connect.

## Screens and overlays

| Class                    | Layer    | Purpose                       |
| ------------------------ | -------- | ----------------------------- |
| `FreestyleScreen`        | Tab root | Freestyle pronunciation       |
| `FlashcardsScreen`       | Tab root | Flashcard deck list           |
| `ASATaskListScreen`      | Tab root | ASA task list, Advanced tab   |
| `ProgressScreen`         | Tab root | Phoneme progress              |
| `FlashcardSessionScreen` | Screen   | A flashcard session           |
| `NumberGameScreen`       | Screen   | Number game                   |
| `ASATaskScreen`          | Screen   | One ASA speaking task         |
| `ASAResultsScreen`       | Screen   | ASA feedback for a task       |
| `ASAProfileScreen`       | Screen   | ASA level and account         |
| `ScoreDetailScreen`      | Overlay  | Per-word pronunciation detail |
| `PhonemeScreen`          | Overlay  | Explanation of one phoneme    |
| `InfoScreen`             | Overlay  | About the app                 |

## Modals

| Modal               | Class                | Opened from        | Back                                                               |
| ------------------- | -------------------- | ------------------ | ------------------------------------------------------------------ |
| Instruction         | `InstructionModal`   | Any tab or Phoneme | Closes, not marked as seen                                         |
| Survey              | `SurveyModal`        | Recording count    | Closes                                                             |
| Secret              | `SecretModal`        | Info               | Closes                                                             |
| Consent             | `ASAOnboarding`      | Task list          | Same as Refuse: goes to Home                                       |
| Background form     | `ASAOnboarding`      | Task list          | Goes to Home, blocked while sending                                |
| Task loading        | `TaskSendingModal`   | Task               | Blocked until an error                                             |
| Profile loading     | `LoadingModal`       | Task list, profile | Blocked until an error                                             |
| Overall feedback    | `ModalScreen.Attach` | Task list          | Closes, counts as declining                                        |
| Results info        | `ModalScreen.Attach` | Results            | Closes                                                             |
| Results dimension   | `ModalScreen.Attach` | Results            | Closes                                                             |
| Results feedback    | `ModalScreen.Attach` | Results            | Closes                                                             |
| Profile settings    | `ModalScreen.Attach` | Profile            | Closes                                                             |
| Delete confirmation | `ModalScreen.Attach` | Settings           | Closes, blocked while deleting. After deleting, closes to the list |
| Profile feedback    | `ModalScreen.Attach` | Profile            | Closes                                                             |

Back leaves an instruction unmarked, as closing one by navigation does today, so it shows
again on the next visit. Only OK marks it as seen.

## Tabs and general screens

Any tab can be selected from any screen on the `Screen` layer. Overlays and modals cover
the tab bar, so they must be closed first.

```mermaid
flowchart TD
    launch(["App launch"]) --> freestyle["Freestyle"]

    freestyle -- "Detail button" --> detail["Score detail (overlay)"]
    freestyle -. "Every 50th recording, if survey not done" .-> survey["Survey (modal)"]

    flashcards["Flashcards"] -- "Deck tap or long press" --> session["Flashcard session"]
    session -- "Back or queue empty" --> flashcards
    session -- "Result text" --> detail
    session -. "Every 200th record, if survey not done" .-> survey

    detail -- "Explain button" --> phoneme["Phoneme (overlay)"]
    progress["Progress"] -- "Phoneme row" --> phoneme
    progress -- "Info button" --> info["Info (overlay)"]
    info -. "Secret button, off in the scene" .-> secret["Secret (modal)"]

    practice["Practice"] -- "Number game button" --> numbergame["Number game"]
    numbergame -- "Back" --> practice
    advanced(["Advanced tab"]) --> asa[["ASA flow, see below"]]
```

Back from an overlay or modal returns to whatever opened it, so those arrows are omitted.

## ASA flow

```mermaid
flowchart TD
    open(["Advanced tab or Home ASA button"]) --> gate{"Onboarding state"}
    gate -- "No consent" --> consent["Consent (modal)"]
    gate -- "Consent, no form" --> form["Background form (modal)"]
    gate -- "Both complete" --> list["Task list"]

    consent -- "Accept" --> form
    consent -- "Refuse or back" --> home["Home"]
    form -- "Server confirms user" --> list
    form -- "Back" --> home

    list -- "Back" --> home
    list -- "Task 1 to 6" --> task["Task"]
    list -. "Automatic after 10 tasks" .-> overall["Overall feedback (modal)"]
    list -- "Profile button" --> profileloading["Profile loading (modal)"]

    profileloading -- "Request succeeds" --> profile["Profile"]
    profileloading -- "Back after failure" --> list
    profile -- "Back" --> list
    profile -- "Dismiss after account deletion" --> gate

    task -- "Back, once any recording has stopped" --> list
    task -- "Send" --> loading["Task loading (modal)"]
    loading -- "Back after failure" --> task
    loading -- "Results button" --> results["Results"]
    results -- "New Task or back" --> list
```

The task list is the Advanced tab's root, and `ASAOnboarding` opens the forms over it each time it
opens, so the tasks are never usable before both are done. Closing either form unfinished goes to
Home rather than revealing the list. Consent missing with the form marked complete opens the consent
sheet, and accepting it asks for the form again, because accepting creates a user the server has
not seen yet.

## Navigator calls

| Situation                | Call                                                                               |
| ------------------------ | ---------------------------------------------------------------------------------- |
| Tab button               | `SelectTab(tabRoot)`                                                               |
| Open a deck              | `Push<FlashcardSessionScreen>()`                                                   |
| Session queue empty      | `PopTo<FlashcardsScreen>()`                                                        |
| Open a task              | `Push<ASATaskScreen>().DisplayTask(task)`                                          |
| Open results             | `Push<ASAResultsScreen>()`                                                         |
| New Task                 | `PopTo<ASATaskListScreen>()`                                                       |
| Back on results          | `HandleBack` calls `PopTo<ASATaskListScreen>()`                                    |
| Profile request succeeds | `Back()` closes the loading popup, then `Push<ASAProfileScreen>()` and `ShowStats` |
| Account deleted          | `PopToRoot()`                                                                      |
| Survey due               | `Open<SurveyModal>()`                                                              |
