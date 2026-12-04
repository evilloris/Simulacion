
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class PantallaCarga : MonoBehaviour
{
    [Header("Interfaz")]
    public Slider barraCarga;
    public TMP_Text textoPorcentaje;
    public TMP_Text textoEstado;

    [Header("Imagenes aleatorias")]
    public Image imagenCarga;
    public Sprite[] imagenesCarga;

    [Header("Configuracion")]
    [Min(0f)]
    public float tiempoMinimo = 2f;

    [Min(0.01f)]
    public float velocidadBarra = 0.8f;

    [Header("Depuracion")]
    public bool mostrarMensajes = true;

    private static string escenaDestino;
    private static bool cargaSolicitada = false;

    private bool cargando = false;

    // Limpia los datos al iniciar una nueva sesion.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarDatos()
    {
        escenaDestino = null;
        cargaSolicitada = false;
    }

    // Se llama desde MenuBoardController.
    public static void Cargar(string destino)
    {
        if (string.IsNullOrEmpty(destino))
        {
            Debug.LogError(
                "PantallaCarga: No se especifico la escena destino.");
            return;
        }

        if (destino == "PantallaCarga")
        {
            Debug.LogError(
                "La escena destino no puede ser PantallaCarga. " +
                "Selecciona Juego en MenuBoardController.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(destino))
        {
            Debug.LogError(
                "La escena no existe en Build Profiles: " + destino);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded("PantallaCarga"))
        {
            Debug.LogError(
                "PantallaCarga no existe en Build Profiles.");
            return;
        }

        escenaDestino = destino;
        cargaSolicitada = true;

        SceneManager.LoadScene("PantallaCarga");
    }

    private void Start()
    {
        // Seleccionar una imagen aleatoria.
        SeleccionarImagenAleatoria();

        // No iniciar si no se presiono JUGAR.
        if (!cargaSolicitada ||
            string.IsNullOrEmpty(escenaDestino))
        {
            if (mostrarMensajes)
            {
                Debug.Log(
                    "PantallaCarga: esperando solicitud del menu.");
            }

            return;
        }

        if (cargando)
            return;

        // Inicializar barra.
        if (barraCarga != null)
        {
            barraCarga.minValue = 0f;
            barraCarga.maxValue = 1f;
            barraCarga.value = 0f;
            barraCarga.interactable = false;
        }

        // Inicializar textos.
        if (textoPorcentaje != null)
            textoPorcentaje.text = "0%";

        if (textoEstado != null)
            textoEstado.text = "PREPARANDO ESCENARIO...";

        StartCoroutine(CargarEscena(escenaDestino));
    }

    // Selecciona una imagen al azar.
    private void SeleccionarImagenAleatoria()
    {
        if (imagenCarga == null)
            return;

        if (imagenesCarga == null ||
            imagenesCarga.Length == 0)
            return;

        // Contar las imagenes validas.
        int cantidadValidas = 0;

        for (int i = 0; i < imagenesCarga.Length; i++)
        {
            if (imagenesCarga[i] != null)
                cantidadValidas++;
        }

        if (cantidadValidas == 0)
            return;

        // Elegir una de las imagenes validas.
        int seleccion = Random.Range(0, cantidadValidas);

        for (int i = 0; i < imagenesCarga.Length; i++)
        {
            if (imagenesCarga[i] == null)
                continue;

            if (seleccion == 0)
            {
                imagenCarga.sprite = imagenesCarga[i];
                imagenCarga.preserveAspect = true;
                imagenCarga.enabled = true;

                if (mostrarMensajes)
                {
                    Debug.Log(
                        "PantallaCarga: imagen seleccionada " + i);
                }

                return;
            }

            seleccion--;
        }
    }

    private IEnumerator CargarEscena(string destino)
    {
        cargando = true;

        yield return null;

        // Comenzar a cargar el escenario.
        AsyncOperation operacion =
            SceneManager.LoadSceneAsync(
                destino,
                LoadSceneMode.Single);

        if (operacion == null)
        {
            Debug.LogError(
                "PantallaCarga: no se pudo iniciar la carga.");

            cargando = false;
            yield break;
        }

        // Esperar antes de activar la escena.
        operacion.allowSceneActivation = false;

        float inicio = Time.realtimeSinceStartup;
        float progresoVisual = 0f;

        // Cargar hasta el 90% interno de Unity.
        while (operacion.progress < 0.9f)
        {
            float progresoReal =
                Mathf.Clamp01(operacion.progress / 0.9f);

            progresoVisual = Mathf.MoveTowards(
                progresoVisual,
                progresoReal,
                velocidadBarra * Time.unscaledDeltaTime);

            ActualizarInterfaz(
                progresoVisual,
                "CARGANDO ESCENARIO...");

            yield return null;
        }

        if (mostrarMensajes)
        {
            Debug.Log(
                "PantallaCarga: escena preparada: " + destino);
        }

        // Completar la barra visual.
        while (progresoVisual < 1f)
        {
            progresoVisual = Mathf.MoveTowards(
                progresoVisual,
                1f,
                velocidadBarra * Time.unscaledDeltaTime);

            ActualizarInterfaz(
                progresoVisual,
                "FINALIZANDO CARGA...");

            yield return null;
        }

        // Respetar tiempo minimo.
        while (Time.realtimeSinceStartup - inicio < tiempoMinimo)
        {
            yield return null;
        }

        ActualizarInterfaz(
            1f,
            "CARGA COMPLETADA");

        yield return new WaitForSecondsRealtime(0.25f);

        if (mostrarMensajes)
        {
            Debug.Log(
                "PantallaCarga: activando escena: " + destino);
        }

        // Limpiar antes de activar la escena,
        // porque este objeto sera destruido.
        cargaSolicitada = false;
        escenaDestino = null;

        // Entrar al juego.
        operacion.allowSceneActivation = true;
    }

    private void ActualizarInterfaz(
        float progreso,
        string estado)
    {
        progreso = Mathf.Clamp01(progreso);

        if (barraCarga != null)
        {
            barraCarga.value = progreso;
        }

        if (textoPorcentaje != null)
        {
            textoPorcentaje.text =
                Mathf.RoundToInt(progreso * 100f) + "%";
        }

        if (textoEstado != null)
        {
            textoEstado.text = estado;
        }
    }
}
