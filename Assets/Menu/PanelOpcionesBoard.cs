
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PanelOpcionesBoard : MonoBehaviour
{
    [Header("Sliders")]
    public Slider sensibilidad;
    public Slider general;
    public Slider musica;
    public Slider efectos;

    [Header("Textos de porcentaje")]
    public TMP_Text porcentajeSensibilidad;
    public TMP_Text porcentajeGeneral;
    public TMP_Text porcentajeMusica;
    public TMP_Text porcentajeEfectos;

    [Header("Sensibilidad real")]
    public float sensibilidadMinima = 0.1f;
    public float sensibilidadMaxima = 10f;

    private bool cargando;

    private void Awake()
    {
        ConfigurarSlider(sensibilidad);
        ConfigurarSlider(general);
        ConfigurarSlider(musica);
        ConfigurarSlider(efectos);

        if (sensibilidad != null)
            sensibilidad.onValueChanged.AddListener(
                delegate { Cambio(); });

        if (general != null)
            general.onValueChanged.AddListener(
                delegate { Cambio(); });

        if (musica != null)
            musica.onValueChanged.AddListener(
                delegate { Cambio(); });

        if (efectos != null)
            efectos.onValueChanged.AddListener(
                delegate { Cambio(); });
    }

    private void ConfigurarSlider(Slider slider)
    {
        if (slider == null) return;

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
    }

    private void OnEnable()
    {
        CargarConfiguracion();
    }

    public void CargarConfiguracion()
    {
        var c = ConfiguracionJuego.Instancia;

        if (c == null)
            return;

        cargando = true;

        if (sensibilidad != null)
        {
            float normalizado = Mathf.InverseLerp(
                sensibilidadMinima,
                sensibilidadMaxima,
                c.datos.sensibilidad);

            sensibilidad.SetValueWithoutNotify(normalizado);
        }

        if (general != null)
            general.SetValueWithoutNotify(
                c.datos.volumenGeneral);

        if (musica != null)
            musica.SetValueWithoutNotify(
                c.datos.volumenMusica);

        if (efectos != null)
            efectos.SetValueWithoutNotify(
                c.datos.volumenEfectos);

        ActualizarPorcentajes();

        cargando = false;
    }

    public void Cambio()
    {
        if (cargando)
            return;

        var c = ConfiguracionJuego.Instancia;

        if (c == null)
            return;

        if (sensibilidad != null)
        {
            c.datos.sensibilidad = Mathf.Lerp(
                sensibilidadMinima,
                sensibilidadMaxima,
                sensibilidad.value);
        }

        if (general != null)
            c.datos.volumenGeneral = general.value;

        if (musica != null)
            c.datos.volumenMusica = musica.value;

        if (efectos != null)
            c.datos.volumenEfectos = efectos.value;

        ActualizarPorcentajes();

        // Aplica los cambios inmediatamente.
        // El archivo .sav se guarda al cerrar opciones.
        c.Aplicar();
    }

    private void ActualizarPorcentajes()
    {
        MostrarPorcentaje(
            porcentajeSensibilidad, sensibilidad);

        MostrarPorcentaje(
            porcentajeGeneral, general);

        MostrarPorcentaje(
            porcentajeMusica, musica);

        MostrarPorcentaje(
            porcentajeEfectos, efectos);
    }

    private void MostrarPorcentaje(TMP_Text texto, Slider slider)
    {
        if (texto == null || slider == null)
            return;

        int porcentaje =
            Mathf.RoundToInt(slider.normalizedValue * 100f);

        texto.text = porcentaje + "%";
    }

    private void OnDestroy()
    {
        if (sensibilidad != null)
            sensibilidad.onValueChanged.RemoveAllListeners();

        if (general != null)
            general.onValueChanged.RemoveAllListeners();

        if (musica != null)
            musica.onValueChanged.RemoveAllListeners();

        if (efectos != null)
            efectos.onValueChanged.RemoveAllListeners();
    }
}
