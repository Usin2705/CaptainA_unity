using System;
using System.Collections.Generic;
using SaySuomi.Diagnostics;
using SaySuomi.Modals;
using SaySuomi.Screens;
using SaySuomi.Storage;
using SaySuomi.Transitions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SaySuomi.Navigation
{
    /// <summary>
    /// The single owner of navigation: the current tab, the stack above it, and back.
    /// See docs/NEW/NAVIGATION.md.
    /// </summary>
    public sealed class Navigator : MonoBehaviour
    {
        private static Navigator instance;

        private readonly Dictionary<Type, AppScreen> screens = new();
        private readonly List<AppScreen> stack = new();
        private readonly List<AppScreen> tabOrder = new();

        private TransitionRunner transition;
        private ModalHost modalHost;
        private AppScreen home;

        /// <summary>
        /// Raised once the new tab is current. After SelectTab its root is active, so its
        /// OnEnable has already run. After PushOnTab the root stays hidden under the new screen.
        /// </summary>
        public event Action<AppScreen> TabChanged;

        public AppScreen CurrentTab { get; private set; }

        private AppScreen Top => stack.Count > 0 ? stack[stack.Count - 1] : CurrentTab;

        private void Awake()
        {
            AppScreen[] found = FindObjectsByType<AppScreen>(FindObjectsInactive.Include);
            if (found.Length == 0)
            {
                // Disabled as well, because Destroy waits for the end of the frame and Update
                // would otherwise run once on a Navigator that was never set up.
                enabled = false;
                Destroy(gameObject);
                return;
            }

            instance = this;
            transition = new TransitionRunner(this);
            modalHost = gameObject.AddComponent<ModalHost>();

            foreach (AppScreen screen in found)
            {
                screens[screen.GetType()] = screen;
            }

            home = Get<HomeScreen>();

            BindAllScreens(found);
            AddBackButtons();

            foreach (AppScreen screen in found)
            {
                if (screen.IsTabRoot && screen != home)
                {
                    screen.gameObject.SetActive(false);
                }
            }

            SurveyTrigger.Due += ShowSurvey;

            CurrentTab = home;
            home.Prepare();

            // Off first, so its OnEnable runs now that popups can open. It may be active in the
            // scene, in which case that already ran before this object existed.
            home.gameObject.SetActive(false);
            home.gameObject.SetActive(true);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Back();
            }
        }

        private void OnDestroy()
        {
            SurveyTrigger.Due -= ShowSurvey;

            if (instance == this)
            {
                instance = null;
            }
        }

        public static Navigator GetManager()
        {
            return instance;
        }

        public T Get<T>()
            where T : AppScreen
        {
            if (screens.TryGetValue(typeof(T), out AppScreen screen))
            {
                return (T)screen;
            }

            Log.Error(nameof(Navigator), $"No {typeof(T).Name} in the scene.");
            return null;
        }

        /// <summary>True when the screen is on the stack, or is the current tab.</summary>
        public bool IsOpen(AppScreen screen)
        {
            return screen == CurrentTab || stack.Contains(screen);
        }

        /// <summary>
        /// Opens a screen. Returns it, active, so the caller can give it data, or null when its
        /// RedirectTarget showed instead.
        /// </summary>
        public T Push<T>()
            where T : AppScreen
        {
            T screen = Get<T>();
            if (screen == null)
            {
                return null;
            }

            FinishTransition();

            if (RedirectsFrom(screen))
            {
                return null;
            }

            if (stack.Contains(screen))
            {
                Log.Warning(nameof(Navigator), $"{typeof(T).Name} is already open.");
                return screen;
            }

            // Hiding the tab root would hide this too, leaving a blank screen with no other clue.
            if (
                screen.Layer == ScreenLayer.Screen
                && screen.transform.IsChildOf(CurrentTab.transform)
            )
            {
                Log.Error(
                    nameof(Navigator),
                    $"{screen.name} is inside the tab root {CurrentTab.name}. "
                        + "Move it under Screens."
                );
            }

            AppScreen below = Top;
            below.Prepare();
            screen.Prepare();

            // On the stack before it activates, because its OnEnable may open a modal above it.
            stack.Add(screen);
            screen.gameObject.SetActive(true);

            below.Group.blocksRaycasts = false;
            screen.Group.blocksRaycasts = false;

            if (screen.Layer == ScreenLayer.Overlay)
            {
                transition.Play(
                    ScreenTransitions.ScreenSeconds,
                    ScreenTransitions.SlideVertical(screen, opening: true),
                    () =>
                    {
                        screen.ResetVisuals();
                        below.ResetVisuals();
                    }
                );
                return screen;
            }

            transition.Play(
                ScreenTransitions.ScreenSeconds,
                ScreenTransitions.Slide(below, screen, forward: true),
                () =>
                {
                    screen.ResetVisuals();
                    HideEverythingBelow(screen);
                }
            );
            return screen;
        }

        public T Open<T>()
            where T : ModalScreen
        {
            T modal = Get<T>();
            if (modal != null)
            {
                Open(modal);
            }

            return modal;
        }

        public void Open(ModalScreen modal)
        {
            FinishTransition();

            if (stack.Contains(modal))
            {
                return;
            }

            modal.Prepare();
            stack.Add(modal);
            modal.gameObject.SetActive(true);
            modalHost.Show(modal);
        }

        /// <summary>The one route for back, whether from a key press or a button.</summary>
        public void Back()
        {
            GoBack(isFromDim: false);
        }

        /// <summary>Returns to a screen on the stack, or to the tab root if T is the current tab.</summary>
        public void PopTo<T>()
            where T : AppScreen
        {
            T screen = Get<T>();
            if (screen == null)
            {
                return;
            }

            if (screen == CurrentTab)
            {
                PopToRoot();
                return;
            }

            int index = stack.IndexOf(screen);
            if (index < 0)
            {
                Log.Warning(nameof(Navigator), $"{typeof(T).Name} is not open.");
                return;
            }

            PopDownTo(index + 1);
        }

        public void PopToRoot()
        {
            PopDownTo(0);
        }

        /// <summary>Shows a tab root, clearing the stack.</summary>
        public void SelectTab(AppScreen tabRoot)
        {
            // The tab bar draws above the dim, so a tab can be tapped while a popup is open. One
            // that cannot be closed is waiting on the server, and its response expects it still
            // open: the profile's loading popup then calls Back, which on Home quits the app.
            if (Top is ModalScreen modal && !modal.Dismissible)
            {
                return;
            }

            FinishTransition();

            // What shows now slides out. Anything above it, such as an overlay or a popup,
            // closes instantly.
            int floor = FloorIndex();
            AppScreen outgoing = floor >= 0 ? stack[floor] : CurrentTab;

            // Equal on a return to the current tab's root, which then slides back like a pop.
            bool forward = tabOrder.IndexOf(tabRoot) > tabOrder.IndexOf(CurrentTab);

            // Cleared first, as the new tab may open a popup of its own in OnEnable. The
            // outgoing entry leaves the stack now, but stays active until it has slid away.
            if (floor >= 0)
            {
                stack.RemoveAt(floor);
            }
            ClearStack();
            CurrentTab = tabRoot;

            if (outgoing == tabRoot)
            {
                TabChanged?.Invoke(tabRoot);
                tabRoot.OnReselected();
                return;
            }

            outgoing.Prepare();
            tabRoot.Prepare();
            tabRoot.gameObject.SetActive(true);
            TabChanged?.Invoke(tabRoot);

            outgoing.Group.blocksRaycasts = false;
            tabRoot.Group.blocksRaycasts = false;

            transition.Play(
                ScreenTransitions.ScreenSeconds,
                ScreenTransitions.Slide(outgoing, tabRoot, forward),
                () =>
                {
                    tabRoot.ResetVisuals();
                    Deactivate(outgoing);
                }
            );
        }

        /// <summary>Selects the Home tab.</summary>
        public void GoHome()
        {
            SelectTab(home);
        }

        /// <summary>
        /// Selects a tab and opens a screen above its root in one slide from what shows now,
        /// rather than a tab slide cut short by a push. Back then returns to that root.
        /// </summary>
        public T PushOnTab<T>(AppScreen tabRoot)
            where T : AppScreen
        {
            T screen = Get<T>();
            if (screen == null)
            {
                return null;
            }

            // Both need the tab root showing: one is already on it, and an overlay covers it.
            if (tabRoot == CurrentTab || screen.Layer != ScreenLayer.Screen)
            {
                SelectTab(tabRoot);
                return Push<T>();
            }

            FinishTransition();

            if (RedirectsFrom(screen))
            {
                return null;
            }

            if (stack.Contains(screen))
            {
                Log.Warning(nameof(Navigator), $"{typeof(T).Name} is already open.");
                return screen;
            }

            int floor = FloorIndex();
            AppScreen outgoing = floor >= 0 ? stack[floor] : CurrentTab;
            bool forward = tabOrder.IndexOf(tabRoot) > tabOrder.IndexOf(CurrentTab);

            // As in SelectTab, the outgoing entry leaves the stack now but stays active until
            // it has slid away.
            if (floor >= 0)
            {
                stack.RemoveAt(floor);
            }
            ClearStack();
            CurrentTab = tabRoot;

            outgoing.Prepare();
            screen.Prepare();

            // On the stack before it activates, because its OnEnable may open a modal above it.
            stack.Add(screen);
            screen.gameObject.SetActive(true);
            TabChanged?.Invoke(tabRoot);

            outgoing.Group.blocksRaycasts = false;
            screen.Group.blocksRaycasts = false;

            transition.Play(
                ScreenTransitions.ScreenSeconds,
                ScreenTransitions.Slide(outgoing, screen, forward),
                () =>
                {
                    screen.ResetVisuals();
                    Deactivate(outgoing);
                }
            );
            return screen;
        }

        internal void BackFromDim()
        {
            // The dim stays up while a modal closes, when the entry on top is already the screen
            // below. Going back from there would close that screen, or quit on the home tab.
            if (!modalHost.IsAnimating)
            {
                GoBack(isFromDim: true);
            }
        }

        /// <summary>Tab roots in tab bar order, which sets the slide direction.</summary>
        internal void SetTabOrder(IEnumerable<AppScreen> tabRoots)
        {
            tabOrder.Clear();
            tabOrder.AddRange(tabRoots);
        }

        // After scene load, so tab bars and screens exist. This runs in every scene, and Awake
        // removes it from any that has no AppScreen.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateAtLaunch()
        {
            var host = new GameObject(nameof(Navigator));
            DontDestroyOnLoad(host);
            host.AddComponent<Navigator>();
        }

        private static void Deactivate(AppScreen screen)
        {
            screen.ResetVisuals();
            screen.gameObject.SetActive(false);
        }

        private void GoBack(bool isFromDim)
        {
            FinishTransition();

            AppScreen top = Top;
            ModalScreen modal = top as ModalScreen;

            // First, so a popup waiting on the server does not reset its form on a back press.
            if (modal != null && !modal.Dismissible)
            {
                return;
            }

            if (top.HandleBack())
            {
                return;
            }

            if (modal != null && !(isFromDim && modal.HasTypedText))
            {
                modal.OnDiscard?.Invoke();
            }

            if (stack.Count > 0)
            {
                PopTop();
                return;
            }

            if (CurrentTab != home)
            {
                GoHome();
                return;
            }

            // Does nothing in the Editor, so this line is how to tell it was reached there.
            Log.Info(nameof(Navigator), "Back on the home tab, quitting.");
            Application.Quit();
        }

        /// <summary>
        /// Sets up every screen now, so all broken paths show up in the Console at launch. One
        /// failing does not stop the others, so they are all reported together, and the app
        /// still opens for whatever else needs testing.
        /// </summary>
        private static void BindAllScreens(AppScreen[] found)
        {
            foreach (AppScreen screen in found)
            {
                try
                {
                    screen.EnsureBound();
                }
                catch (Exception exception)
                {
                    Log.Error(
                        nameof(Navigator),
                        $"Could not set up {screen.GetType().Name}.",
                        screen
                    );
                    Log.Exception(exception, screen);
                }
            }
        }

        private void AddBackButtons()
        {
            GameObject template = Get<ASATaskScreen>().BackButtonTemplate;

            foreach (AppScreen screen in screens.Values)
            {
                if (screen.ShowsBackButton)
                {
                    ScreenBackButton.AddTo(screen, template);
                }
            }
        }

        private void ShowSurvey()
        {
            Open<SurveyModal>();
        }

        /// <summary>
        /// Selects the screen's RedirectTarget instead of showing it, if it names one. Returns
        /// true if it did. A target already showing hears of it through OnReselected.
        /// </summary>
        private bool RedirectsFrom(AppScreen screen)
        {
            AppScreen target = screen.RedirectTarget;
            if (target == null)
            {
                return false;
            }

            if (!target.IsTabRoot)
            {
                Log.Error(
                    nameof(Navigator),
                    $"{screen.GetType().Name} redirects to {target.name}, "
                        + "which is not a tab root, so it opens anyway."
                );
                return false;
            }

            Log.Info(
                nameof(Navigator),
                $"{screen.GetType().Name} cannot be used yet, "
                    + $"so {target.GetType().Name} shows instead."
            );
            SelectTab(target);
            return true;
        }

        private void FinishTransition()
        {
            transition.Snap();
            modalHost.Snap();
        }

        /// <summary>Closes everything above count entries, animating only the top one.</summary>
        private void PopDownTo(int count)
        {
            FinishTransition();

            if (stack.Count <= count)
            {
                return;
            }

            for (int i = stack.Count - 2; i >= count; i--)
            {
                Deactivate(stack[i]);
                stack.RemoveAt(i);
            }

            PopTop();
        }

        private void PopTop()
        {
            // Before anything closes, so a screen that cannot be used is never shown again.
            if (RedirectsFrom(stack.Count > 1 ? stack[stack.Count - 2] : CurrentTab))
            {
                return;
            }

            AppScreen top = stack[stack.Count - 1];
            stack.RemoveAt(stack.Count - 1);

            // Before revealing, because the screen revealed may open a modal in OnEnable, and
            // this must still slide the screen rather than that modal.
            AppScreen below = Top;

            // Needed even when the top entry hid nothing, because PopDownTo may have just closed
            // a Screen layer entry from the middle of the stack.
            RevealVisibleEntries();

            if (top is ModalScreen modal)
            {
                modalHost.Hide(modal, Top as ModalScreen);
                return;
            }

            top.Group.blocksRaycasts = false;

            if (top.Layer == ScreenLayer.Overlay)
            {
                transition.Play(
                    ScreenTransitions.ScreenSeconds,
                    ScreenTransitions.SlideVertical(top, opening: false),
                    () => Deactivate(top)
                );
                return;
            }

            below.Group.blocksRaycasts = false;

            transition.Play(
                ScreenTransitions.ScreenSeconds,
                ScreenTransitions.Slide(top, below, forward: false),
                () =>
                {
                    below.ResetVisuals();
                    Deactivate(top);
                }
            );
        }

        /// <summary>
        /// Reactivates what a closing Screen layer entry was hiding: the nearest Screen layer
        /// entry and any overlays above it, bottom-up, so each OnEnable sees the one below.
        /// </summary>
        private void RevealVisibleEntries()
        {
            int first = FloorIndex();
            AppScreen floor = first >= 0 ? stack[first] : CurrentTab;
            floor.Prepare();
            floor.gameObject.SetActive(true);

            for (int i = first + 1; i < stack.Count; i++)
            {
                stack[i].Prepare();
                stack[i].gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// The highest Screen layer entry, which hides everything below it, or -1 when the
        /// tab root is not hidden.
        /// </summary>
        private int FloorIndex()
        {
            int index = stack.Count - 1;
            while (index >= 0 && stack[index].Layer != ScreenLayer.Screen)
            {
                index--;
            }

            return index;
        }

        private void HideEverythingBelow(AppScreen screen)
        {
            for (int i = stack.IndexOf(screen) - 1; i >= 0; i--)
            {
                Deactivate(stack[i]);
            }

            Deactivate(CurrentTab);
        }

        private void ClearStack()
        {
            for (int i = stack.Count - 1; i >= 0; i--)
            {
                Deactivate(stack[i]);
            }

            stack.Clear();
            modalHost.HideDim();
        }
    }
}
