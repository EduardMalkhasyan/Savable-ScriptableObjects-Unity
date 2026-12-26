using UnityEngine;

namespace Project.Tools.SOHelp
{
    [DisallowMultipleComponent]
    public class SOLoaderRunner : MonoBehaviour
    {
        private static SOLoaderRunner instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (instance != null)
            {
                return;
            }

            SOLoaderRegistry.Clear();

            GameObject holder = new GameObject(nameof(SOLoaderRunner));
            holder.hideFlags = HideFlags.HideAndDontSave;
            instance = holder.AddComponent<SOLoaderRunner>();
            DontDestroyOnLoad(holder);

            Application.quitting -= FlushOnQuit;
            Application.quitting += FlushOnQuit;
        }

        private static void FlushOnQuit()
        {
            SOLoaderRegistry.FlushAll();
        }

        private void LateUpdate()
        {
            SOLoaderRegistry.Flush();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                SOLoaderRegistry.FlushAll();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus == false)
            {
                SOLoaderRegistry.FlushAll();
            }
        }

        private void OnApplicationQuit()
        {
            SOLoaderRegistry.FlushAll();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                Application.quitting -= FlushOnQuit;
                instance = null;
            }
        }
    }
}
