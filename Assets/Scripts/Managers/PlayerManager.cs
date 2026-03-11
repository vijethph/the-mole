using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using FalseAlarm.Player;

namespace FalseAlarm.Managers
{
    public class PlayerManager : MonoBehaviour
    {

        Mole mole;
        ThiefController thief;
        BasePlayer playerActive;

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

            Debug.Log($"[PlayerManager] Active character set to: {playerActive.GetType().Name}");
        }

    }
}