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

        [SerializeField] InputActionAsset inputActions;

        public event Action<float>? MoveEvent;
        public event Action? JumpEvent, JumpCanceledEvent, DashEvent, AttackEvent, InteractEvent, PauseEvent;

        static InputReader? instance;
        InputActionMap? gameplayMap;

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

        void OnEnable() => EnsureBound();

        void OnDisable() => inputActions?.Disable();

        void EnsureBound()
        {
            if (gameplayMap == null && inputActions != null)
            {
                gameplayMap = inputActions.FindActionMap(GameplayMap);
                if (gameplayMap == null)
                {
                    Debug.LogError($"[InputReader] Missing action map '{GameplayMap}'.");
                    return;
                }

                BindAction("Move", OnMove, OnMoveCanceled);
                BindAction("Jump", OnJump, OnJumpCanceled);
                BindAction("Dash", OnDash, null);
                BindAction("Attack", OnAttack, null);
                BindAction("Interact", OnInteract, null);
                BindAction("Pause", OnPause, null);
            }
            gameplayMap?.Enable();
        }

        void BindAction(string name, Action<InputAction.CallbackContext> performed, Action<InputAction.CallbackContext>? canceled)
        {
            var action = gameplayMap!.FindAction(name);
            if (action == null)
            {
                Debug.LogError($"[InputReader] Missing action '{name}' in '{GameplayMap}' map.");
                return;
            }
            action.performed += performed;
            if (canceled != null) action.canceled += canceled;
        }

        void OnMove(InputAction.CallbackContext ctx) => MoveEvent?.Invoke(ctx.ReadValue<float>());
        void OnMoveCanceled(InputAction.CallbackContext _) => MoveEvent?.Invoke(0);
        void OnJump(InputAction.CallbackContext _) => JumpEvent?.Invoke();
        void OnJumpCanceled(InputAction.CallbackContext _) => JumpCanceledEvent?.Invoke();
        void OnDash(InputAction.CallbackContext _) => DashEvent?.Invoke();
        void OnAttack(InputAction.CallbackContext _) => AttackEvent?.Invoke();
        void OnInteract(InputAction.CallbackContext _) => InteractEvent?.Invoke();
        void OnPause(InputAction.CallbackContext _) => PauseEvent?.Invoke();

        /// <summary>Menu/dialogue mode: gameplay actions off; the UI map stays enabled for EventSystem navigation.</summary>
        public void EnableUIInput() => gameplayMap?.Disable();

        /// <summary>Back to play mode.</summary>
        public void EnableGameplayInput() => gameplayMap?.Enable();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => instance = null;
    }
}
