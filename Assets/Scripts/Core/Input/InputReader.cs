using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Core.Input
{
    [CreateAssetMenu(fileName = "InputReader", menuName = "DragonBlaze/Input/Input Reader")]
    public sealed class InputReader : ScriptableObject
    {
        public const string ResourceKey = nameof(InputReader);

        const string GameplayMap = "Gameplay";
        const string UIMap = "UI";
        const string MoveActionName = "Move";
        const string JumpActionName = "Jump";
        const string DashActionName = "Dash";
        const string AttackActionName = "Attack";
        const string InteractActionName = "Interact";
        const string PauseActionName = "Pause";

        [SerializeField] InputActionAsset inputActions;

        public event Action<float>? MoveEvent;
        public event Action? JumpEvent, JumpCanceledEvent, DashEvent, AttackEvent, InteractEvent, PauseEvent;

        public static bool UsingGamepad { get; private set; }
        public static event Action<bool>? DeviceChanged;

        const string BindingOverridesKey = "input.bindings";

        static InputReader? instance;
        InputActionMap? gameplayMap, uiMap;
        InputAction? moveAction, jumpAction, dashAction, attackAction, interactAction, pauseAction, uiInteractAction;
        bool overridesLoaded;

        /// <summary>Resolves the shared reader from Resources so no scene wiring is required. Null when the asset is missing.</summary>
        public static InputReader? Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<InputReader>(ResourceKey);
                // A loaded ScriptableObject may not have had OnEnable run, so bind explicitly.
                instance?.EnsureBound();
                return instance;
            }
        }

        internal bool HasActionMaps => gameplayMap != null;

        void OnDisable()
        {
            gameplayMap?.Disable();
            uiMap?.Disable();
        }

        // Binding is separate from enabling: the active gameplay state decides when the map turns on,
        // and ScriptableObject lifecycle callbacks can run before the input runtime is ready. Maps and
        // actions are cached per asset but re-resolved if Unity rebuilds the asset's map instances.
        void EnsureBound()
        {
            if (inputActions == null) return;
            EnsureOverrides();

            var map = inputActions.FindActionMap(GameplayMap);
            if (map == null)
            {
                Debug.LogError($"[InputReader] Missing action map '{GameplayMap}'.");
                return;
            }
            if (!ReferenceEquals(map, gameplayMap))
            {
                UnbindGameplay();
                gameplayMap = map;
                moveAction = ResolveAction(map, MoveActionName);
                jumpAction = ResolveAction(map, JumpActionName);
                dashAction = ResolveAction(map, DashActionName);
                attackAction = ResolveAction(map, AttackActionName);
                interactAction = ResolveAction(map, InteractActionName);
                pauseAction = ResolveAction(map, PauseActionName);
                BindAction(moveAction, OnMove, OnMoveCanceled);
                BindAction(jumpAction, OnJump, OnJumpCanceled);
                BindAction(dashAction, OnDash, null);
                BindAction(attackAction, OnAttack, null);
                BindAction(interactAction, OnInteract, null);
                BindAction(pauseAction, OnPause, null);
            }

            var menu = inputActions.FindActionMap(UIMap);
            if (menu == null)
            {
                Debug.LogError($"[InputReader] Missing action map '{UIMap}'.");
                return;
            }
            if (!ReferenceEquals(menu, uiMap))
            {
                UnbindUI();
                uiMap = menu;
                uiInteractAction = ResolveAction(menu, InteractActionName);
                BindAction(uiInteractAction, OnInteract, null);
            }
        }

        InputAction? ResolveAction(InputActionMap map, string name)
        {
            var action = map.FindAction(name);
            if (action == null) Debug.LogError($"[InputReader] Missing action '{name}' in '{map.name}' map.");
            return action;
        }

        static void BindAction(InputAction? action, Action<InputAction.CallbackContext> performed, Action<InputAction.CallbackContext>? canceled)
        {
            if (action == null) return;
            action.performed += performed;
            if (canceled != null) action.canceled += canceled;
        }

        void UnbindGameplay()
        {
            if (moveAction != null) { moveAction.performed -= OnMove; moveAction.canceled -= OnMoveCanceled; }
            if (jumpAction != null) { jumpAction.performed -= OnJump; jumpAction.canceled -= OnJumpCanceled; }
            if (dashAction != null) dashAction.performed -= OnDash;
            if (attackAction != null) attackAction.performed -= OnAttack;
            if (interactAction != null) interactAction.performed -= OnInteract;
            if (pauseAction != null) pauseAction.performed -= OnPause;
            moveAction = jumpAction = dashAction = attackAction = interactAction = pauseAction = null;
        }

        void UnbindUI()
        {
            if (uiInteractAction != null) uiInteractAction.performed -= OnInteract;
            uiInteractAction = null;
        }

        static void TrackDevice(InputDevice? device)
        {
            if (device == null) return;
            bool gamepad = device is Gamepad;
            if (gamepad == UsingGamepad) return;
            UsingGamepad = gamepad;
            DeviceChanged?.Invoke(gamepad);
        }

        void OnMove(InputAction.CallbackContext ctx)
        {
            TrackDevice(ctx.control?.device);
            MoveEvent?.Invoke(ctx.ReadValue<float>());
        }

        void OnMoveCanceled(InputAction.CallbackContext ctx)
        {
            TrackDevice(ctx.control?.device);
            MoveEvent?.Invoke(0);
        }

        void OnJump(InputAction.CallbackContext ctx)
        {
            TrackDevice(ctx.control?.device);
            JumpEvent?.Invoke();
        }

        void OnJumpCanceled(InputAction.CallbackContext ctx)
        {
            TrackDevice(ctx.control?.device);
            JumpCanceledEvent?.Invoke();
        }

        void OnDash(InputAction.CallbackContext ctx)
        {
            TrackDevice(ctx.control?.device);
            DashEvent?.Invoke();
        }

        void OnAttack(InputAction.CallbackContext ctx)
        {
            TrackDevice(ctx.control?.device);
            AttackEvent?.Invoke();
        }

        void OnInteract(InputAction.CallbackContext ctx)
        {
            TrackDevice(ctx.control?.device);
            InteractEvent?.Invoke();
        }

        void OnPause(InputAction.CallbackContext ctx)
        {
            TrackDevice(ctx.control?.device);
            PauseEvent?.Invoke();
        }

        void EnsureOverrides()
        {
            if (overridesLoaded || inputActions == null) return;
            overridesLoaded = true;
            string json = PlayerPrefs.GetString(BindingOverridesKey, string.Empty);
            if (!string.IsNullOrEmpty(json)) inputActions.LoadBindingOverridesFromJson(json);
        }

        /// <summary>Resolves a gameplay action for UI/rebinding code.</summary>
        public InputAction? FindAction(string actionName)
        {
            EnsureBound();
            return actionName switch
            {
                MoveActionName => moveAction,
                JumpActionName => jumpAction,
                DashActionName => dashAction,
                AttackActionName => attackAction,
                InteractActionName => interactAction,
                PauseActionName => pauseAction,
                _ => gameplayMap?.FindAction(actionName),
            };
        }

        public void SaveBindingOverrides()
        {
            if (inputActions == null) return;
            PlayerPrefs.SetString(BindingOverridesKey, inputActions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        /// <summary>Drops every persisted rebind so controls return to the defaults in the actions asset.</summary>
        public void ResetBindingOverrides()
        {
            if (inputActions == null) return;
            inputActions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(BindingOverridesKey);
            PlayerPrefs.Save();
        }

        /// <summary>Menu mode: gameplay actions off, UI interaction on.</summary>
        public void EnableUIInput()
        {
            EnsureBound();
            gameplayMap?.Disable();
            uiMap?.Enable();
        }

        /// <summary>Back to play mode.</summary>
        public void EnableGameplayInput()
        {
            EnsureBound();
            uiMap?.Disable();
            gameplayMap?.Enable();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            instance = null;
            UsingGamepad = false;
            DeviceChanged = null;
        }

        void OnEnable()
        {
            overridesLoaded = false;
            EnsureOverrides();
        }
    }
}
