using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Punto de entrada de "Ecos del Crepúsculo" (escena Assets/Scenes/Game.unity).
/// Crea los sistemas del juego (audio, efectos, flujo e interfaz) y arranca en la pantalla de título.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    [Tooltip("Base de datos del juego. Si está vacía se carga Resources/GameDatabase.")]
    public GameDatabase database;
    [Tooltip("Luz global 2D de la escena (su intensidad cambia en los mundos oscuros).")]
    public Light2D globalLight;
    [Tooltip("Luz puntual 2D desactivada que sirve de plantilla para faros, portal y el jugador.")]
    public GameObject pointLightTemplate;

    // Start (y no Awake) para que la cámara y la luz de la escena ya hayan hecho su Awake.
    void Start()
    {
        Application.targetFrameRate = 60;
        Time.timeScale = 1f;

        if (database == null) database = Resources.Load<GameDatabase>("GameDatabase");
        if (database == null)
        {
            Debug.LogError("No se encuentra la base de datos del juego (Assets/Resources/GameDatabase.asset).");
            enabled = false;
            return;
        }
        if (database.heroes == null || database.heroes.Length == 0)
        {
            Debug.LogError("La base de datos no tiene héroes configurados.");
            enabled = false;
            return;
        }

        if (globalLight == null) globalLight = FindAnyObjectByType<Light2D>();
        if (GetComponent<Camera>() == null && Camera.main != null && Camera.main.GetComponent<GameCamera>() == null)
            Camera.main.gameObject.AddComponent<GameCamera>();

        gameObject.AddComponent<GameAudio>();
        gameObject.AddComponent<Fx>();
        var flow = gameObject.AddComponent<GameFlow>();
        gameObject.AddComponent<GameUI>();
        flow.Init(database, globalLight, pointLightTemplate);
    }
}
