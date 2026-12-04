
using UnityEngine;

[RequireComponent(typeof(Light))]
public class LuzParpadeante : MonoBehaviour
{
    [Header("Intensidad del foco")]
    public float intensidadBase = 2f;
    public float intensidadMinima = 0.8f;
    public float intensidadMaxima = 2.5f;

    [Header("Variacion constante")]
    public float velocidadVariacion = 3f;

    [Range(0f, 1f)]
    public float irregularidad = 0.6f;

    [Header("Fluctuaciones rapidas")]
    public bool fluctuacionesRapidas = true;

    public float velocidadRapida = 15f;

    [Range(0f, 1f)]
    public float fuerzaRapida = 0.15f;

    [Header("Caidas ocasionales")]
    public bool permitirCaidas = true;

    [Range(0f, 1f)]
    public float probabilidadCaida = 0.25f;

    public float intensidadCaida = 0.5f;
    public float velocidadRecuperacion = 5f;

    [Header("Suavizado")]
    public float suavizado = 8f;

    private Light foco;

    private float semillaLenta;
    private float semillaRapida;

    private float caidaActual = 0f;
    private float siguienteCaida;

    private void Awake()
    {
        foco = GetComponent<Light>();

        semillaLenta = Random.Range(0f, 1000f);
        semillaRapida = Random.Range(0f, 1000f);
    }

    private void Start()
    {
        foco.intensity = intensidadBase;
        ProgramarCaida();
    }

    private void Update()
    {
        float tiempo = Time.time;

        // Variacion lenta y continua
        float ruidoLento = Mathf.PerlinNoise(
            semillaLenta,
            tiempo * velocidadVariacion
        );

        float intensidadObjetivo = Mathf.Lerp(
            intensidadMinima,
            intensidadMaxima,
            ruidoLento
        );

        // Combinar con la intensidad base
        intensidadObjetivo = Mathf.Lerp(
            intensidadBase,
            intensidadObjetivo,
            irregularidad
        );

        // Pequeñas fluctuaciones rápidas
        if (fluctuacionesRapidas)
        {
            float ruidoRapido = Mathf.PerlinNoise(
                semillaRapida,
                tiempo * velocidadRapida
            );

            float variacion =
                (ruidoRapido - 0.5f) *
                fuerzaRapida * 2f;

            intensidadObjetivo += variacion;
        }

        // Caidas ocasionales de corriente
        if (permitirCaidas && tiempo >= siguienteCaida)
        {
            if (Random.value < probabilidadCaida)
            {
                caidaActual = intensidadCaida;
            }

            ProgramarCaida();
        }

        // Recuperacion progresiva
        caidaActual = Mathf.MoveTowards(
            caidaActual,
            0f,
            velocidadRecuperacion * Time.deltaTime
        );

        intensidadObjetivo -= caidaActual;

        intensidadObjetivo = Mathf.Clamp(
            intensidadObjetivo,
            intensidadMinima,
            intensidadMaxima
        );

        // Transicion suave entre intensidades
        foco.intensity = Mathf.Lerp(
            foco.intensity,
            intensidadObjetivo,
            1f - Mathf.Exp(-suavizado * Time.deltaTime)
        );
    }

    private void ProgramarCaida()
    {
        siguienteCaida =
            Time.time + Random.Range(1.5f, 5f);
    }
}
