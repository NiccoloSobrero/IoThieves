using Minigames;
using UnityEngine;

namespace Scenes.Testing
{
    public class TestingDesktopMinigame : MonoBehaviour
    {
        [SerializeField] private FolderContentScrObj desktop;
        
        [SerializeField] private DesktopMinigame desktopMinigame;

        private void Start()
        {
            desktopMinigame.InitMinigame(desktop);
        }
    }
}
