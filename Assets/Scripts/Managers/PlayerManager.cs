using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TheMole.Player;

namespace TheMole.Managers
{
    public class PlayerManager : MonoBehaviour
    {
        Mole mole;
        ThiefController thief;
        BasePlayer playerActive;

        /// <summary>Fired whenever the active character changes (for UI indicators).</summary>
        public event System.Action<BasePlayer> OnActiveChanged;

        /// <summary>The currently controlled character (Thief or Mole), or null.</summary>
        public BasePlayer ActiveCharacter => playerActive;

        public void Start()
        {
            mole = FindAnyObjectByType<Mole>();
            thief = FindAnyObjectByType<ThiefController>();

            Debug.Log($"[PlayerManager] Start - Thief found: {thief is not null}, Mole found: {mole is not null}");

            if (mole is not null)
                mole.block();

            if (thief is not null)
                setCharacter(thief);
            else if (mole is not null)
                setCharacter(mole);
            else
                Debug.LogError("[PlayerManager] No ThiefController or Mole found in scene.");
        }

        private void Update()
        {
            // Tab switches characters — implemented here so it works regardless of
            // uGUI selection state (the Change button's selected-ness no longer matters).
            if (Input.GetKeyDown(KeyCode.Tab))
                TryTabSwitch();
        }

        /// <summary>
        /// Tab entry point (public for testing). Switches characters unless a
        /// blocking UI owns the screen (pause menu, game-over/complete menus).
        /// </summary>
        public void TryTabSwitch()
        {
            if (IsUiBlockingInput()) return;
            changeCharacter();
        }

        private static bool IsUiBlockingInput()
        {
            TheMole.UI.PauseMenu pause = FindAnyObjectByType<TheMole.UI.PauseMenu>();
            if (pause is not null && pause.IsPaused) return true;

            if (GameManager.Instance is not null && GameManager.Instance.IsEndStateOpen) return true;

            return false;
        }

        public void changeCharacter()
        {
            Debug.Log($"[PlayerManager] changeCharacter requested. Current active: {playerActive?.GetType().Name ?? "None"}");

            if (playerActive is null)
            {
                Debug.LogWarning("[PlayerManager] Cannot switch character: no active player.");
                return;
            }

            if (playerActive is ThiefController)
            {
                if (mole is null)
                {
                    Debug.LogWarning("[PlayerManager] Cannot switch to Mole: missing Mole in scene.");
                    return;
                }

                setCharacter(mole);
                return;
            }

            if (thief is null)
            {
                Debug.LogWarning("[PlayerManager] Cannot switch to Thief: missing ThiefController in scene.");
                return;
            }

            setCharacter(thief);
        }

        public void setCharacter(BasePlayer player)
        {
            if (player is null)
            {
                Debug.LogWarning("[PlayerManager] setCharacter received null player.");
                return;
            }

            if (playerActive)
                playerActive.block();

            playerActive = player;
            playerActive.setUp();

            OnActiveChanged?.Invoke(playerActive);

            Debug.Log($"[PlayerManager] Active character set to: {playerActive.GetType().Name}");
        }

    }
}