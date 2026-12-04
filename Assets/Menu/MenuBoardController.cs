
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public class MenuBoardController : MonoBehaviour
{
    [Header("Escena")]
    public string escenaJuego = "Juego";

#if UNITY_EDITOR
    [SerializeField]
    private UnityEditor.SceneAsset escenaSeleccionada;

    private void OnValidate()
    {
        if (escenaSeleccionada != null)
            escenaJuego = escenaSeleccionada.name;
    }
#endif

    [Header("Camara")]
    public Camera camara;

    [Header("Objetos 3D")]
    public GameObject objetoJugar;
    public GameObject objetoOpciones;
    public GameObject objetoSalir;

    [Header("GUI de configuracion")]
    public OpcionesBoardGUI controladorOpciones;

    [Header("Iluminacion al seleccionar")]
    [Min(1f)]
    public float multiplicadorBrillo = 1.5f;

    [Header("Deteccion del mouse")]
    public float distanciaRaycast = 100f;
    public LayerMask capasInteractuables = ~0;

    [Header("Controles")]
    public bool permitirMouse = true;
    public bool permitirTeclado = true;
    public bool permitirClickMouse = true;

    private GameObject[] objetos;
    private Renderer[][] renderizadores;
    private Color[][] coloresOriginales;
    private string[][] propiedadesColor;

    private MaterialPropertyBlock bloqueMaterial;

    private int indiceActual = 0;
    private bool opcionesAbiertas = false;
    private Vector3 ultimaPosicionMouse;
    private bool posicionMouseInicializada = false;

    private void Awake()
    {
        objetos = new GameObject[]
        {
            objetoJugar,
            objetoOpciones,
            objetoSalir
        };

        renderizadores = new Renderer[objetos.Length][];
        coloresOriginales = new Color[objetos.Length][];
        propiedadesColor = new string[objetos.Length][];

        bloqueMaterial = new MaterialPropertyBlock();

        GuardarMaterialesOriginales();
    }

    private void Start()
    {
        if (camara == null)
            camara = Camera.main;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (controladorOpciones == null)
            controladorOpciones =
                FindObjectOfType<OpcionesBoardGUI>(true);

        if (controladorOpciones != null)
        {
            controladorOpciones.menu = this;
            controladorOpciones.gameObject.SetActive(false);
        }

        opcionesAbiertas = false;

        MostrarObjetos(true);
        Seleccionar(0);
        ultimaPosicionMouse = Input.mousePosition;
        posicionMouseInicializada = true;
    }

    private void Update()
    {
        if (opcionesAbiertas)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                CerrarOpciones();

            return;
        }

        if (permitirMouse)
            DetectarMouse();

        if (!permitirTeclado)
            return;

        if (Input.GetKeyDown(KeyCode.A) ||
            Input.GetKeyDown(KeyCode.LeftArrow))
        {
            Seleccionar(indiceActual - 1);
        }

        if (Input.GetKeyDown(KeyCode.D) ||
            Input.GetKeyDown(KeyCode.RightArrow))
        {
            Seleccionar(indiceActual + 1);
        }

        if (Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            EjecutarSeleccion();
        }
    }

    // Guarda el color original de cada material.
    private void GuardarMaterialesOriginales()
    {
        for (int i = 0; i < objetos.Length; i++)
        {
            if (objetos[i] == null)
                continue;

            renderizadores[i] =
                objetos[i].GetComponentsInChildren<Renderer>(true);

            int totalMateriales = 0;

            foreach (Renderer renderer in renderizadores[i])
            {
                totalMateriales += renderer.sharedMaterials.Length;
            }

            coloresOriginales[i] = new Color[totalMateriales];
            propiedadesColor[i] = new string[totalMateriales];

            int indiceMaterial = 0;

            foreach (Renderer renderer in renderizadores[i])
            {
                Material[] materiales = renderer.sharedMaterials;

                foreach (Material material in materiales)
                {
                    string propiedad = "";

                    Color color = Color.white;

                    if (material != null)
                    {
                        if (material.HasProperty("_BaseColor"))
                        {
                            propiedad = "_BaseColor";
                            color = material.GetColor(propiedad);
                        }
                        else if (material.HasProperty("_Color"))
                        {
                            propiedad = "_Color";
                            color = material.GetColor(propiedad);
                        }
                    }

                    propiedadesColor[i][indiceMaterial] = propiedad;
                    coloresOriginales[i][indiceMaterial] = color;

                    indiceMaterial++;
                }
            }
        }
    }

    // Misma estrategia que ControladorMouseMenu: RaycastAll ordenado,
    // buscando los Post-it en los padres de cada Collider.
    private void DetectarMouse()
    {
        if (camara == null)
            return;

        Vector3 posicion = Input.mousePosition;
        bool mouseSeMovio = !posicionMouseInicializada ||
            (posicion - ultimaPosicionMouse).sqrMagnitude > 0.01f;
        ultimaPosicionMouse = posicion;
        posicionMouseInicializada = true;

        Ray rayo = camara.ScreenPointToRay(posicion);
        RaycastHit[] impactos = Physics.RaycastAll(
            rayo, distanciaRaycast, capasInteractuables,
            QueryTriggerInteraction.Collide);
        Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));

        int indiceDetectado = -1;
        foreach (RaycastHit impacto in impactos)
        {
            Transform actual = impacto.collider.transform;
            while (actual != null)
            {
                for (int i = 0; i < objetos.Length; i++)
                {
                    if (objetos[i] != null &&
                        actual == objetos[i].transform)
                    {
                        indiceDetectado = i;
                        break;
                    }
                }
                if (indiceDetectado >= 0)
                    break;
                actual = actual.parent;
            }
            if (indiceDetectado >= 0)
                break;
        }

        // La seleccion del teclado permanece hasta que se mueva el mouse.
        // Si sale de los Post-it, se quita el resaltado.
        if (mouseSeMovio && indiceActual != indiceDetectado)
            SeleccionarConMouse(indiceDetectado);

        // El click siempre ejecuta el objeto que esta debajo del mouse.
        if (permitirClickMouse && Input.GetMouseButtonDown(0) &&
            indiceDetectado >= 0)
        {
            SeleccionarConMouse(indiceDetectado);
            EjecutarSeleccion();
        }
    }

    public void Seleccionar(int indice)
    {
        if (opcionesAbiertas)
            return;

        indiceActual =
            (indice + objetos.Length) % objetos.Length;

        ActualizarColores();
    }

    // Compatibilidad con BotonPostIt.
    public void SeleccionarConMouse(int indice)
    {
        if (opcionesAbiertas || indice < -1 || indice >= objetos.Length)
            return;

        if (indiceActual == indice)
            return;

        indiceActual = indice;
        ActualizarColores();
    }

    // Mantiene el color original y aumenta su brillo.
    private void ActualizarColores()
    {
        for (int i = 0; i < renderizadores.Length; i++)
        {
            if (renderizadores[i] == null)
                continue;

            bool seleccionado = i == indiceActual;

            int indiceMaterial = 0;

            foreach (Renderer renderer in renderizadores[i])
            {
                if (renderer == null)
                    continue;

                Material[] materiales = renderer.sharedMaterials;

                for (int m = 0; m < materiales.Length; m++)
                {
                    string propiedad =
                        propiedadesColor[i][indiceMaterial];

                    Color original =
                        coloresOriginales[i][indiceMaterial];

                    indiceMaterial++;

                    if (string.IsNullOrEmpty(propiedad))
                        continue;

                    Color nuevoColor = seleccionado
                        ? original * multiplicadorBrillo
                        : original;

                    nuevoColor.a = original.a;

                    renderer.GetPropertyBlock(bloqueMaterial, m);

                    bloqueMaterial.SetColor(
                        propiedad,
                        nuevoColor);

                    renderer.SetPropertyBlock(
                        bloqueMaterial,
                        m);
                }
            }
        }
    }

    private void EjecutarSeleccion()
    {
        switch (indiceActual)
        {
            case 0:
                Jugar();
                break;

            case 1:
                AbrirOpciones();
                break;

            case 2:
                Salir();
                break;
        }
    }

    private void MostrarObjetos(bool mostrar)
    {
        foreach (GameObject objeto in objetos)
        {
            if (objeto != null)
                objeto.SetActive(mostrar);
        }
    }

    public void AbrirOpciones()
    {
        if (opcionesAbiertas)
            return;

        if (controladorOpciones == null)
        {
            Debug.LogError(
                "No asignaste OpcionesBoardGUI.",
                this);
            return;
        }

        controladorOpciones.menu = this;

        opcionesAbiertas = true;

        MostrarObjetos(false);

        controladorOpciones.gameObject.SetActive(true);
        controladorOpciones.enabled = true;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void CerrarOpciones()
    {
        if (!opcionesAbiertas)
            return;

        GuardarConfiguracion();

        opcionesAbiertas = false;

        if (controladorOpciones != null)
            controladorOpciones.gameObject.SetActive(false);

        MostrarObjetos(true);
        Seleccionar(indiceActual);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void Jugar()
    {
        GuardarConfiguracion();
        PantallaCarga.Cargar(escenaJuego);
    }

    private void GuardarConfiguracion()
    {
        if (ConfiguracionJuego.Instancia != null)
            ConfiguracionJuego.Instancia.Actualizar();
    }

    public void Salir()
    {
        GuardarConfiguracion();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
