using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Opsive.ThirdPersonController
{
    public class CharacterDeath : Respawner
    {
        [SerializeField]
        private bool missionCriticalCharacter;
        public override void Spawn()
        {
            transform.SetParent(KopliSoft.Game.PlayerCharacter.Container);

            if (missionCriticalCharacter)
            {
                Destroy(GameObject.Find("Menu UI"));
                SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
            }
        }
    }
}
