using System;
using System.IO;
using UnityEngine;

[Serializable]
public class DatosConfiguracion
{
    public float sensibilidad = 2f;
    public float volumenGeneral = 1f;
    public float volumenMusica = .7f;
    public float volumenEfectos = 1f;
    public int calidadGrafica = 2;
    public bool pantallaCompleta = true;
}

public class ConfiguracionJuego : MonoBehaviour
{
    public static ConfiguracionJuego Instancia { get; private set; }
    public DatosConfiguracion datos = new DatosConfiguracion();
    public event Action AlCambiarConfiguracion;
    public static string RutaArchivo => Path.Combine(Application.persistentDataPath, "configuracion.sav");
    void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
        DontDestroyOnLoad(gameObject);
        if (File.Exists(RutaArchivo))
        {
            try { JsonUtility.FromJsonOverwrite(File.ReadAllText(RutaArchivo), datos); }
            catch (Exception e) { Debug.LogWarning("No se pudo leer el .sav: " + e.Message); }
        }
        else Guardar();
        Aplicar();
    }
    public void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            string tmp = RutaArchivo + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(datos, true));
            if (File.Exists(RutaArchivo)) File.Delete(RutaArchivo);
            File.Move(tmp, RutaArchivo);
        }
        catch (Exception e) { Debug.LogError("No se pudo guardar .sav: " + e.Message); }
    }
    public void Aplicar()
    {
        datos.sensibilidad = Mathf.Clamp(datos.sensibilidad, .1f, 10f);
        datos.volumenGeneral = Mathf.Clamp01(datos.volumenGeneral);
        datos.volumenMusica = Mathf.Clamp01(datos.volumenMusica);
        datos.volumenEfectos = Mathf.Clamp01(datos.volumenEfectos);
        AudioListener.volume = datos.volumenGeneral;
        if (QualitySettings.names.Length > 0)
            QualitySettings.SetQualityLevel(Mathf.Clamp(datos.calidadGrafica, 0, QualitySettings.names.Length - 1), true);
        Screen.fullScreen = datos.pantallaCompleta;
        AlCambiarConfiguracion?.Invoke();
    }
    public void Actualizar() { Aplicar(); Guardar(); }
}
