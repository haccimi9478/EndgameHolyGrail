using MCPForUnity.Editor.Services;
using UnityEditor;
using UnityEngine;

namespace HGW.Editor
{
    [InitializeOnLoad]
    public static class McpAutoConfigure
    {
        private const string ConfiguredKey = "HGW.MCP.AutoConfigured";

        static McpAutoConfigure()
        {
            EditorApplication.delayCall += Configure;
        }

        private static void Configure()
        {
            EditorPrefs.SetBool("MCPForUnity.UseHttpTransport", true);
            EditorPrefs.SetString("MCPForUnity.HttpTransportScope", "local");
            EditorPrefs.SetString("MCPForUnity.HttpUrl", "http://127.0.0.1:8080");
            EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
            EditorPrefs.SetBool("MCPForUnity.HttpServerLaunchConfirmed", true);

            if (!MCPServiceLocator.Server.IsLocalHttpServerReachable())
            {
                var started = MCPServiceLocator.Server.StartLocalHttpServer(quiet: true);
                if (!started)
                {
                    Debug.LogWarning("HGW: Unity MCP HTTP server could not be started. Open Window > MCP for Unity and check the server runtime.");
                    return;
                }
            }

            if (!SessionState.GetBool(ConfiguredKey, false))
            {
                SessionState.SetBool(ConfiguredKey, true);
                Debug.Log("HGW: Unity MCP configured at http://127.0.0.1:8080/mcp with auto-start enabled.");
            }
        }
    }
}
