using UnityEngine;
using UnityEngine.SceneManagement;

namespace HGW.Core
{
    public sealed class BootstrapLoader : MonoBehaviour
    {
        [SerializeField] private string nextScene = "MainMenu";

        private void Start()
        {
            SceneManager.LoadScene(nextScene);
        }
    }
}
