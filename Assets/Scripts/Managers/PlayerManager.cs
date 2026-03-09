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
            // mole.block(); // we need to block this one or thief depending on whic one we start with

            thief = FindAnyObjectByType<ThiefController>();

            setCharacter(thief);
        }

        public void changeCharacter()
        {
            if (playerActive is ThiefController)
            {
                setCharacter(mole);
            }
            else
                setCharacter(thief);
        }

        public void setCharacter(BasePlayer player)
        {
            if (playerActive)
                playerActive.block();
            playerActive = player;
            playerActive.setUp();
        }

    }
}