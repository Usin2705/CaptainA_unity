# Screens

Every screen and modal in the app, and how they connect.

## Screens and overlays

| Class                    | Layer    | Purpose                            |
| ------------------------ | -------- | ---------------------------------- |
| `HomeScreen`             | Tab root | Home tab, shown at launch          |
| `PracticeScreen`         | Tab root | Practice tab                       |
| `ASATaskListScreen`      | Tab root | ASA task list, Advanced tab        |
| `ASAProfileScreen`       | Tab root | ASA level and account, Profile tab |
| `FreestyleScreen`        | Screen   | Freestyle pronunciation            |
| `FlashcardsScreen`       | Screen   | Flashcard deck list                |
| `FlashcardSessionScreen` | Screen   | A flashcard session                |
| `NumberGameScreen`       | Screen   | Number game                        |
| `ProgressScreen`         | Screen   | Phoneme progress                   |
| `ASATaskScreen`          | Screen   | One ASA speaking task              |
| `ASAResultsScreen`       | Screen   | ASA feedback for a task            |
| `AboutScreen`            | Overlay  | About the app                      |

## Modals

| Modal                 | Class                          | Opened from                  | Back                                                         |
| --------------------- | ------------------------------ | ---------------------------- | ------------------------------------------------------------ |
| Instruction           | `InstructionModal`             | Several screens              | Closes, not marked as seen                                   |
| Survey                | `SurveyModal`                  | Recording count              | Closes                                                       |
| Score detail          | `ScoreDetailModal`             | Freestyle, flashcard session | Closes                                                       |
| Phoneme               | `PhonemeModal`                 | Score detail, Progress       | Closes                                                       |
| Flashcards done       | `FlashcardsDoneModal`          | Flashcard session            | Goes back to the decks                                       |
| Secret                | `SecretModal`                  | About                        | Closes                                                       |
| Consent               | `ASAConsentModal`              | Task list                    | Same as Refuse: goes to Home                                 |
| Background form       | `ASABackgroundModal`           | Task list                    | Returns to the consent sheet, blocked while sending          |
| Task loading          | `ASATaskSendingModal`          | Task                         | Blocked until an error                                       |
| Overall feedback      | `FeedbackModal`                | Task list                    | Closes, counts as declining                                  |
| Results info          | `ModalScreen.Attach`           | Results                      | Closes                                                       |
| Results dimension     | `ModalScreen.Attach`           | Results                      | Closes                                                       |
| Results feedback      | `ModalScreen.Attach`           | Results                      | Closes                                                       |
| Profile not available | `ModalScreen.Attach`           | Profile                      | Goes to Home; Continue goes to the task list                 |
| Profile loading       | `ASAProfileLoadingModal`       | Profile                      | Blocked until an error                                       |
| Profile settings      | `ASAProfileSettingsModal`      | Profile                      | Closes                                                       |
| Delete confirmation   | `ASAProfileDeleteConfirmModal` | Settings                     | Closes, blocked while deleting. After deleting, goes to Home |
| Profile feedback      | `FeedbackModal`                | Profile                      | Closes                                                       |

Freestyle, Flashcards, the task list, Progress and Phoneme each open their own instruction.
Home opens the what's-new modal when `APP_VERSION` is higher than the version saved in
`PREF_SEEN_VERSION`. Back leaves either modal unmarked, as closing one by navigation does
today, so it shows again on the next visit. Only OK marks it as seen.

## Tabs and general screens

The tab bar has Home, Practice, Advanced and Profile.

Any tab can be selected from any screen, overlay or modal, and selecting one closes the
overlays and modals. A modal waiting on the server, such as task or profile loading, blocks the
tab bar until it can be closed. Back on a tab root goes to Home, and back on Home quits the app.

```mermaid
flowchart TD
    launch(["App launch"]) --> home["Home"]
    home -- "ASA button" --> asa[["ASA flow, see below"]]
    home -- "Profile button" --> profile[["Profile, see below"]]
    home -- "About SaySuomi button, always last" --> about["About (overlay)"]
    advanced(["Advanced tab"]) --> asa
    profiletab(["Profile tab"]) --> profile

    practice["Practice"] -- "Freestyle button" --> freestyle["Freestyle"]
    practice -- "Flashcards button" --> flashcards["Flashcards"]
    practice -- "Number game button" --> numbergame["Number game"]
    practice -- "Progress button, always last" --> progress["Progress"]
    freestyle -- "Back" --> practice
    flashcards -- "Back" --> practice
    numbergame -- "Back" --> practice
    progress -- "Back" --> practice

    freestyle -- "Detail button" --> detail["Score detail (modal)"]
    freestyle -. "Every 50th recording, if survey not done" .-> survey["Survey (modal)"]

    flashcards -- "Study or Learn more button" --> session["Flashcard session"]
    session -- "Back" --> flashcards
    session -- "Last card graded" --> done["Flashcards done (modal)"]
    done -- "Back to decks" --> flashcards
    session -- "Detail button or result text" --> detail
    session -. "Every 200th graded card, if survey not done" .-> survey

    detail -- "Explain button" --> phoneme["Phoneme (modal)"]
    progress -- "Phoneme row" --> phoneme
    about -. "Secret button, off in the scene" .-> secret["Secret (modal)"]
```

Home's Freestyle, Flashcards and Number game buttons open the same screens over the Practice tab,
so the tab bar moves to Practice and back returns there, as if they had been opened from Practice.

Back from an overlay or modal returns to whatever opened it, so those arrows are omitted.

## ASA flow

```mermaid
flowchart TD
    open(["Advanced tab or Home ASA button"]) --> gate{"Onboarding state"}
    gate -- "No consent, or expired" --> consent["Consent (modal)"]
    gate -- "Consent, no form" --> form["Background form (modal)"]
    gate -- "Both complete" --> list["Task list"]

    consent -- "Accept" --> form
    consent -- "Refuse or back" --> home["Home"]
    form -- "Server confirms user" --> list
    form -- "Back" --> consent

    list -- "Back" --> home
    list -- "Task 1 to 6" --> task["Task"]
    list -. "Automatic after 10 tasks" .-> overall["Overall feedback (modal)"]

    task -- "Back, once any recording has stopped" --> list
    task -- "Send" --> loading["Task loading (modal)"]
    loading -- "Back or dim after failure" --> task
    loading -- "Results button" --> results["Results"]
    results -- "New Task or back" --> list
```

Leaving the task screen deletes the recording from the device, whether or not it was sent. Until
then the learner can listen to it, and send it again if sending failed.

The task list is the Advanced tab's root, and `ASAOnboarding` opens the forms over it each time it
opens, so the tasks are never usable before both are done. Back goes from the form to the consent
sheet, and from there to Home, rather than revealing the list. Returning to the sheet takes the
consent back, but keeps the answers on the form.

The task and results screens check the same two forms each time they would open, or show again on
back, and show the task list instead while either is missing. Selecting the Advanced tab while a
form is open closes it, so the task list opens the missing form again rather than revealing the
tasks.

Continue only records the time of the consent in memory. Send then stores it with a new guid and the
time the form was sent, and a failed send removes them again. Closing the app before the server
confirms the user therefore starts over from the consent sheet. Selecting another tab keeps the
consent for up to 72 hours while the app runs, which is checked when the task list opens and when
the form is sent.

## Profile

```mermaid
flowchart TD
    open(["Profile tab or Home profile button"]) --> gate{"Onboarding state"}
    gate -- "Either form missing" --> unavailable["Profile not available (modal)"]
    gate -- "Both complete" --> fresh{"Task sent since the last load?"}
    fresh -- "Yes, or nothing loaded yet" --> loading["Profile loading (modal)"]
    fresh -- "No" --> profile["Profile"]

    unavailable -- "Continue" --> tasks["ASA task list, which opens the missing form"]
    unavailable -- "Back or dim" --> home["Home"]
    loading -- "Request succeeds" --> profile
    loading -- "Back after failure" --> profile
    profile -- "Advance or Revert" --> loading
    profile -- "Back" --> home
    profile -- "Dismiss after account deletion" --> home
```

The profile is the Profile tab's root and checks the same two forms as the task list each time it
opens. It does not open the forms itself: Continue on the modal goes to the task list, which does.
With either one missing there is no account to load, so only the top panel shows, behind the Profile
not available modal, and none of the placeholder values do. Selecting the Profile tab while that
modal is open closes it, so the profile opens it again.

Otherwise it fetches the profile only when nothing is stored yet, or when `TasksSent` has changed
since the last load, because only a new task moves the comparison. Each other visit draws the stored
response again, without animation. A level change always fetches again, and deleting the account
drops the stored response. `ShowProfile` draws every part of the screen each time, because a level
change does not run `OnEnable`, and anything left out would keep showing the old level.

While it loads, the earlier profile stays behind the modal. With none stored, only the top panel and
the settings button show, never the scene's placeholder values. The modal stays up for at least 0.5
seconds, so a fast reply does not cut the tab slide short.

If the request fails, the earlier profile stays. With none stored, a notice with the reason takes its
place. Opening the profile again, or selecting its tab, tries again.

## Navigator calls

| Situation                       | Call                                                  |
| ------------------------------- | ----------------------------------------------------- |
| Tab button                      | `SelectTab(tabRoot)`                                  |
| Home ASA or profile button      | `SelectTab(Get<T>())`                                 |
| Practice button                 | `Push<T>()`                                           |
| Home practice button            | `PushOnTab<T>(Get<PracticeScreen>())`                 |
| Open a deck                     | `Push<FlashcardSessionScreen>()`                      |
| Session queue empty             | `PopTo<FlashcardsScreen>()`                           |
| Open a task                     | `Push<ASATaskScreen>().DisplayTask(task)`             |
| Open results                    | `Push<ASAResultsScreen>()`                            |
| New Task                        | `PopTo<ASATaskListScreen>()`                          |
| Back on results                 | `HandleBack` calls `PopTo<ASATaskListScreen>()`       |
| Profile request succeeds        | `Back()` closes the loading modal, then `ShowProfile` |
| Profile not available closes    | `GoHome()`                                            |
| Profile not available, Continue | `SelectTab(Get<ASATaskListScreen>())`                 |
| Account deleted                 | `GoHome()`                                            |
| Survey due                      | `Open<SurveyModal>()`                                 |
