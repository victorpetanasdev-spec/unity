using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Cambia de escena con las teclas F1..F9 (el número es el índice en File > Build Profiles / Build Settings).
/// Útil para recorrer rápidamente todas las escenas temáticas.
/// </summary>
public class SceneHotkeys : MonoBehaviour
{
    static readonly Key[] Keys =
    {
        Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8, Key.F9
    };

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        int n = Mathf.Min(SceneManager.sceneCountInBuildSettings, Keys.Length);
        for (int i = 0; i < n; i++)
            if (kb[Keys[i]].wasPressedThisFrame) { SceneManager.LoadScene(i); return; }
    }

    void OnGUI()
    {
        GUI.Label(new Rect(10, Screen.height - 26, 600, 22),
            $"Escena: {SceneManager.GetActiveScene().name}   |   F1..F{Mathf.Min(9, SceneManager.sceneCountInBuildSettings)}: cambiar de escena");
    }
}
