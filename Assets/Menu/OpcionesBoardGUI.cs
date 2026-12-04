
using UnityEngine;

// Panel funcional sin dependencias de prefabs UI ni TextMeshPro.
public class OpcionesBoardGUI : MonoBehaviour
{
    public MenuBoardController menu;
    public MenuPausa menuPausa;
    public GUISkin estiloOpcional;

    [Header("Escala")]
    [Range(0.5f, 3f)]
    public float escalaGUI = 1f;

    void OnGUI()
    {
        var c = ConfiguracionJuego.Instancia;
        if (c == null) return;

        // INICIO ESCALA
        float escala = Mathf.Max(0.01f, escalaGUI);
        Matrix4x4 matrizAnterior = GUI.matrix;

        GUI.matrix = matrizAnterior *
            Matrix4x4.TRS(
                new Vector3(
                    Screen.width * (1f - escala) / 2f,
                    Screen.height * (1f - escala) / 2f,
                    0f
                ),
                Quaternion.identity,
                new Vector3(escala, escala, 1f)
            );

        float w = Mathf.Min(510, Screen.width - 30);
        float h = Mathf.Min(490, Screen.height - 30);
        Rect r = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);
        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), "");
        GUILayout.BeginArea(r, GUI.skin.box);
        GUILayout.Space(12);
        GUILayout.Label("OPCIONES", GUI.skin.box);
        GUILayout.Space(10);
        bool cambio = false;
        cambio |= Slider("Sensibilidad", ref c.datos.sensibilidad, .1f, 10f);
        cambio |= Slider("Volumen general", ref c.datos.volumenGeneral, 0f, 1f);
        cambio |= Slider("Musica", ref c.datos.volumenMusica, 0f, 1f);
        cambio |= Slider("Efectos", ref c.datos.volumenEfectos, 0f, 1f);
        GUILayout.Space(8);
        GUILayout.Label("Calidad grafica: " + QualitySettings.names[Mathf.Clamp(c.datos.calidadGrafica, 0, QualitySettings.names.Length - 1)]);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("-", GUILayout.Width(60))) { c.datos.calidadGrafica = Mathf.Max(0, c.datos.calidadGrafica - 1); cambio = true; }
        if (GUILayout.Button("+", GUILayout.Width(60))) { c.datos.calidadGrafica = Mathf.Min(QualitySettings.names.Length - 1, c.datos.calidadGrafica + 1); cambio = true; }
        GUILayout.EndHorizontal();
        bool pantalla = GUILayout.Toggle(c.datos.pantallaCompleta, "Pantalla completa");
        if (pantalla != c.datos.pantallaCompleta) { c.datos.pantallaCompleta = pantalla; cambio = true; }
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("VOLVER", GUILayout.Height(42)))
        {
            if (menuPausa != null)
                menuPausa.CerrarOpciones();
            else if (menu != null)
                menu.CerrarOpciones();
        }
        GUILayout.EndArea();

        // FIN ESCALA: restaurar matriz original.
        GUI.matrix = matrizAnterior;

        if (cambio) c.Actualizar();
    }

    bool Slider(string nombre, ref float valor, float min, float max)
    {
        GUILayout.Label(nombre + ": " + valor.ToString("0.0"));
        float nuevo = GUILayout.HorizontalSlider(valor, min, max);
        if (Mathf.Abs(nuevo - valor) < .0001f) return false;
        valor = nuevo;
        return true;
    }
}
