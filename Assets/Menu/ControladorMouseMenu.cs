using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class ControladorMouseMenu : MonoBehaviour
{
    [Header("Camara del menu")]
    public Camera camaraMenu;

    [Header("Deteccion")]
    public float distanciaMaxima = 100f;
    public string tagInteractuable = "objeto";

    [Header("Cursor")]
    public bool mostrarCursor = true;
    [Tooltip("Mantiene el cursor libre y visible aunque otro script intente bloquearlo.")]
    public bool forzarCursorLibre = true;

    [Header("Estado al entrar al menu")]
    [Tooltip("Al cargar la escena: Time.timeScale = 1 y AudioListener.pause = false. " +
             "Evita que quede todo congelado despues de morir o pausar en el juego.")]
    public bool restablecerEstadoAlIniciar = true;

    [Header("Persistencia")]
    [Tooltip("Si esta activo, este objeto no se destruye al cambiar de escena (DontDestroyOnLoad). " +
             "Solo funciona si el objeto esta en la raiz de la jerarquia.")]
    public bool persistirEntreEscenas = false;

    [Header("Efecto al apuntar")]
    public bool cambiarEscala = true;
    public float multiplicadorEscala = 1.05f;
    public float velocidadEscala = 10f;

    [Header("Radio - Apagado")]
    [Min(0.1f)]
    public float tiempoMantenerParaApagar = 1f;

    [Header("Sonido automatico de la mascara")]
    [Tooltip("Nombre del objeto de la escena que suena al hacer click.")]
    public string nombreObjetoMascara = "Freddy Mask";
    [Tooltip("Nombre del archivo de audio (sin extension). Se asigna solo.")]
    public string nombreSonidoMascara = "fnaf-12-3-freddys-nose-sound";
    [Tooltip("Se rellena solo en el editor. Si esta vacio al jugar, se busca en una carpeta Resources.")]
    public AudioClip sonidoMascara;
    [Range(0f, 1f)]
    public float volumenMascara = 1f;

    [Header("Depuracion")]
    public bool mostrarDebug = true;

    [Serializable]
    public class ObjetoMenu
    {
        [Header("Objeto 3D")]
        public GameObject objeto;

        [Header("Evento al hacer click")]
        public UnityEvent alHacerClick;

        [Header("Radio / Audios aleatorios")]
        public bool usarAudiosAleatorios = false;

        [Tooltip("AudioSource de la radio")]
        public AudioSource audioSource;

        public AudioClip[] audios;

        [Range(0f, 1f)]
        public float volumen = 1f;

        public bool repetirCanciones = true;

        [Header("Optimizacion")]
        public bool precargarAudios = true;

        // Se guarda solo (no se ve en el Inspector). Sirve para volver a enlazar
        // el objeto si la escena se recarga y la referencia original se pierde.
        [HideInInspector]
        public string nombreGuardado;

        [NonSerialized]
        public int ultimoAudio = -1;

        [NonSerialized]
        public double tiempoInicioRadio = -1;

        [NonSerialized]
        public double tiempoAcumuladoRadio = 0;

        [NonSerialized]
        public bool radioEncendida = false;

        [NonSerialized]
        public bool radioPreparada = false;
    }

    [Header("Acciones de los objetos")]
    public List<ObjetoMenu> objetos = new List<ObjetoMenu>();

    private Transform objetoActual;

    private readonly Dictionary<Transform, Vector3> escalasOriginales =
        new Dictionary<Transform, Vector3>();

    private readonly Dictionary<Transform, ObjetoMenu> mapa =
        new Dictionary<Transform, ObjetoMenu>();

    private readonly List<Transform> objetosDestruidos =
        new List<Transform>();

    private bool tagValido = true;
    private AudioSource fuenteMascara;
    private bool avisoSonidoMostrado;

    // Solo puede haber un controlador activo: si al volver al menu quedara
    // uno viejo y otro nuevo, el viejo se desactiva (NUNCA se destruye).
    private static ControladorMouseMenu instanciaActiva;
    private string escenaOrigen;

    // Control del click largo.
    private float tiempoInicioClick;
    private bool clickMantenido;
    private bool accionLargaEjecutada;
    private Transform objetoPresionado;

    // ------------------------------------------------------------------
    void OnValidate()
    {
        GuardarNombres();

#if UNITY_EDITOR
        if (sonidoMascara == null)
            UnityEditor.EditorApplication.delayCall += AsignarSonidoEnEditor;
#endif
    }

#if UNITY_EDITOR
    // Busca en el proyecto el audio con ese nombre y lo asigna solo.
    void AsignarSonidoEnEditor()
    {
        if (this == null || sonidoMascara != null || string.IsNullOrEmpty(nombreSonidoMascara))
            return;

        string[] guids = UnityEditor.AssetDatabase.FindAssets(nombreSonidoMascara + " t:AudioClip");

        if (guids.Length == 0)
            guids = UnityEditor.AssetDatabase.FindAssets("t:AudioClip");

        foreach (string guid in guids)
        {
            string ruta = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            string nombre = System.IO.Path.GetFileNameWithoutExtension(ruta);

            if (string.Equals(nombre, nombreSonidoMascara, StringComparison.OrdinalIgnoreCase))
            {
                sonidoMascara = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
                UnityEditor.EditorUtility.SetDirty(this);
                Debug.Log("ControladorMouseMenu: sonido de la mascara asignado automaticamente: " + ruta);
                return;
            }
        }
    }
#endif

    void GuardarNombres()
    {
        if (objetos == null)
            return;

        foreach (ObjetoMenu e in objetos)
        {
            if (e != null && e.objeto != null)
                e.nombreGuardado = e.objeto.name;
        }
    }

    void Awake()
    {
        escenaOrigen = SceneManager.GetActiveScene().name;

        // Este controlador siempre debe quedar activo al cargar la escena.
        enabled = true;

        // Opcional: que el objeto sobreviva al cambio de escena.
        if (persistirEntreEscenas && transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
            escenaOrigen = SceneManager.GetActiveScene().name;
        }

        if (instanciaActiva != null && instanciaActiva != this &&
            instanciaActiva.gameObject.scene != gameObject.scene)
        {
            // Nunca se destruye nada: solo se desactiva el componente viejo.
            // El GameObject (y todo lo que tenga) se queda intacto.
            instanciaActiva.enabled = false;

            if (mostrarDebug)
            {
                Debug.Log(
                    "ControladorMouseMenu: se desactiva el controlador anterior " +
                    "(sin destruirlo)."
                );
            }
        }
        instanciaActiva = this;

#if UNITY_EDITOR
        AsignarSonidoEnEditor();
#endif

        // Se hace en Awake para que ocurra antes que cualquier Start.
        if (restablecerEstadoAlIniciar)
            RestablecerEstado();

        ValidarTag();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    void OnDestroy()
    {
        if (instanciaActiva == this)
            instanciaActiva = null;
    }

    // Al recargarse la escena del menu se vuelve a preparar este controlador
    // y se asegura que el objeto y el script esten activos.
    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo != LoadSceneMode.Single || escena.name != escenaOrigen)
            return;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        enabled = true;
        instanciaActiva = this;

        if (restablecerEstadoAlIniciar)
            RestablecerEstado();

        ReconstruirMapa();

        objetoActual = null;
        objetoPresionado = null;
        clickMantenido = false;
    }

    // Un controlador persistente NO debe actuar fuera de la escena del menu
    // (por ejemplo, forzando el cursor visible dentro de la partida).
    bool EnEscenaCorrecta()
    {
        if (gameObject.scene.name != "DontDestroyOnLoad")
            return true;

        return SceneManager.GetActiveScene().name == escenaOrigen;
    }

    void RestablecerEstado()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = mostrarCursor;
    }

    // Si el tag no existe en el proyecto, CompareTag lanza una excepcion
    // en cada frame y todo el script deja de funcionar. Aqui lo evitamos.
    void ValidarTag()
    {
        tagValido = false;

        if (!string.IsNullOrEmpty(tagInteractuable))
        {
            try
            {
                GameObject.FindGameObjectWithTag(tagInteractuable);
                tagValido = true;
            }
            catch (UnityException)
            {
                tagValido = false;
            }
        }

        if (!tagValido)
        {
            Debug.LogError(
                "ControladorMouseMenu: el tag '" + tagInteractuable +
                "' NO existe en el proyecto (revisa mayusculas/minusculas en " +
                "Edit > Project Settings > Tags and Layers). " +
                "Mientras tanto se usaran solo los objetos de la lista."
            );
        }
    }

    void Start()
    {
        enabled = true;

        ObtenerCamara();

        if (camaraMenu == null)
        {
            Debug.LogError(
                "ControladorMouseMenu: No hay camara asignada."
            );
        }

        GuardarNombres();
        ReconstruirMapa();

        foreach (ObjetoMenu elemento in objetos)
        {
            if (elemento.objeto == null)
                continue;

            Transform t = elemento.objeto.transform;

            if (!escalasOriginales.ContainsKey(t))
            {
                escalasOriginales.Add(
                    t,
                    t.localScale
                );
            }

            if (elemento.usarAudiosAleatorios)
                PrepararRadio(elemento);
        }

        if (mostrarDebug)
        {
            Debug.Log(
                "ControladorMouseMenu iniciado | escena activa: '" +
                SceneManager.GetActiveScene().name + "' | vive en: '" +
                gameObject.scene.name + "' | objetos en lista: " + objetos.Count
            );

            Diagnosticar();
        }
    }

    void ReconstruirMapa()
    {
        mapa.Clear();

        foreach (ObjetoMenu elemento in objetos)
        {
            if (elemento.objeto != null)
                mapa[elemento.objeto.transform] = elemento;
        }
    }

    // Avisos utiles en la consola para saber por que algo no responde.
    void Diagnosticar()
    {
        if (Time.timeScale == 0f)
            Debug.LogWarning("ControladorMouseMenu: Time.timeScale es 0.");

        for (int i = 0; i < objetos.Count; i++)
        {
            ObjetoMenu e = objetos[i];

            if (e.objeto == null)
            {
                Debug.LogWarning(
                    "ControladorMouseMenu: el elemento " + i +
                    " de la lista no tiene objeto asignado."
                );
                continue;
            }

            if (e.objeto.GetComponentInChildren<Collider>(true) == null)
            {
                Debug.LogWarning(
                    "ControladorMouseMenu: '" + e.objeto.name +
                    "' no tiene ningun Collider (ni en sus hijos), " +
                    "el raycast no puede detectarlo."
                );
            }
        }
    }

    // Busca una camara valida si la actual es nula o esta desactivada.
    Camera ObtenerCamara()
    {
        if (camaraMenu != null && camaraMenu.isActiveAndEnabled)
            return camaraMenu;

        Camera principal = Camera.main;
        if (principal != null && principal.isActiveAndEnabled)
        {
            camaraMenu = principal;
            return camaraMenu;
        }

        foreach (Camera c in Camera.allCameras)
        {
            if (c != null && c.isActiveAndEnabled && c.targetTexture == null)
            {
                camaraMenu = c;
                return camaraMenu;
            }
        }

        return null;
    }

    void MantenerCursorLibre()
    {
        if (Cursor.lockState != CursorLockMode.None)
            Cursor.lockState = CursorLockMode.None;

        if (Cursor.visible != mostrarCursor)
            Cursor.visible = mostrarCursor;
    }

    // ------------------------------------------------------------------
    void Update()
    {
        if (!EnEscenaCorrecta())
            return;

        if (forzarCursorLibre)
            MantenerCursorLibre();

        DetectarObjeto();
        ActualizarEscalas();

        // Comenzar a contar al presionar.
        if (Input.GetMouseButtonDown(0))
        {
            tiempoInicioClick = Time.unscaledTime;
            clickMantenido = true;
            accionLargaEjecutada = false;
            objetoPresionado = objetoActual;

            if (mostrarDebug && objetoActual == null)
                LogClickSinObjeto();
        }

        // Comprobar si mantiene presionado.
        if (clickMantenido && Input.GetMouseButton(0))
        {
            float duracion =
                Time.unscaledTime - tiempoInicioClick;

            if (duracion >= tiempoMantenerParaApagar &&
                !accionLargaEjecutada &&
                objetoPresionado != null &&
                objetoActual == objetoPresionado)
            {
                ObjetoMenu elemento =
                    BuscarObjeto(objetoPresionado);

                if (elemento != null &&
                    elemento.usarAudiosAleatorios &&
                    elemento.radioEncendida)
                {
                    ApagarRadio(elemento);
                    accionLargaEjecutada = true;
                }
            }
        }

        // Ejecutar click corto al soltar.
        if (Input.GetMouseButtonUp(0))
        {
            float duracion =
                Time.unscaledTime - tiempoInicioClick;

            if (clickMantenido &&
                !accionLargaEjecutada &&
                objetoPresionado != null &&
                objetoActual == objetoPresionado &&
                duracion < tiempoMantenerParaApagar)
            {
                if (mostrarDebug)
                {
                    Debug.Log(
                        "Has interactuado con " +
                        objetoPresionado.gameObject.name
                    );
                }

                EjecutarAccion(objetoPresionado);
            }

            clickMantenido = false;
            accionLargaEjecutada = false;
            objetoPresionado = null;
        }
    }

    // Diagnostico: que golpea el rayo cuando haces click y no se detecta ningun objeto.
    void LogClickSinObjeto()
    {
        Camera cam = ObtenerCamara();

        if (cam == null)
        {
            Debug.LogWarning("ControladorMouseMenu: click sin camara valida.");
            return;
        }

        Ray rayo = cam.ScreenPointToRay(Input.mousePosition);

        RaycastHit[] impactos = Physics.RaycastAll(
            rayo, distanciaMaxima, ~0, QueryTriggerInteraction.Collide
        );

        if (impactos.Length == 0)
        {
            Debug.LogWarning(
                "ControladorMouseMenu: click sin objeto. El rayo no golpeo NINGUN collider " +
                "(camara: '" + cam.name + "', cursor: " + Cursor.lockState + ")."
            );
            return;
        }

        Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));

        string lista = "";
        for (int i = 0; i < impactos.Length && i < 4; i++)
        {
            Transform h = impactos[i].collider.transform;
            lista += "'" + h.name + "' (tag " + h.tag + ", escena " +
                     h.gameObject.scene.name + ") ";
        }

        Debug.LogWarning(
            "ControladorMouseMenu: click sin objeto valido. El rayo golpeo: " + lista
        );
    }

    int ContarOyentes()
    {
#if UNITY_2023_1_OR_NEWER
        return FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length;
#else
        return FindObjectsOfType<AudioListener>().Length;
#endif
    }

    // Busca el elemento de la lista que corresponde al transform
    // (o a uno de sus padres).
    ObjetoMenu BuscarObjeto(Transform transformObjeto)
    {
        Transform t = transformObjeto;

        while (t != null)
        {
            if (mapa.TryGetValue(t, out ObjetoMenu elemento))
                return elemento;

            t = t.parent;
        }

        return null;
    }

    void PrepararRadio(ObjetoMenu elemento)
    {
        if (elemento.objeto == null)
            return;

        if (elemento.audioSource == null)
        {
            elemento.audioSource =
                elemento.objeto.GetComponent<AudioSource>();
        }

        if (elemento.audioSource == null)
        {
            elemento.audioSource =
                elemento.objeto.AddComponent<AudioSource>();
        }

        AudioSource fuente = elemento.audioSource;

        fuente.playOnAwake = false;
        fuente.loop = elemento.repetirCanciones;
        fuente.volume = elemento.volumen;
        fuente.mute = false;
        fuente.ignoreListenerPause = true;

        fuente.Stop();
        fuente.clip = null;

        elemento.ultimoAudio = -1;
        elemento.tiempoInicioRadio = -1;
        elemento.tiempoAcumuladoRadio = 0;
        elemento.radioEncendida = false;
        elemento.radioPreparada = true;

        // Solicitar carga anticipada de canciones.
        if (elemento.precargarAudios &&
            elemento.audios != null)
        {
            foreach (AudioClip clip in elemento.audios)
            {
                if (clip == null)
                    continue;

                if (clip.loadState == AudioDataLoadState.Unloaded)
                {
                    clip.LoadAudioData();
                }
            }
        }
    }

    void DetectarObjeto()
    {
        Camera cam = ObtenerCamara();

        if (cam == null)
        {
            objetoActual = null;
            return;
        }

        Ray rayo = cam.ScreenPointToRay(
            Input.mousePosition
        );

        RaycastHit[] impactos = Physics.RaycastAll(
            rayo,
            distanciaMaxima,
            ~0,
            QueryTriggerInteraction.Collide
        );

        Array.Sort(
            impactos,
            (a, b) => a.distance.CompareTo(b.distance)
        );

        Transform nuevoObjeto = null;

        foreach (RaycastHit impacto in impactos)
        {
            Transform actual = impacto.collider.transform;

            while (actual != null)
            {
                // Vale si es un objeto de la lista o si tiene el tag.
                bool coincide =
                    mapa.ContainsKey(actual) ||
                    (tagValido && actual.CompareTag(tagInteractuable));

                if (coincide)
                {
                    nuevoObjeto = actual;
                    break;
                }

                actual = actual.parent;
            }

            if (nuevoObjeto != null)
                break;
        }

        // Objeto detectado que no esta en la lista (por ejemplo, tras recargar la
        // escena): intentamos volver a enlazarlo por nombre.
        if (nuevoObjeto != null && BuscarObjeto(nuevoObjeto) == null)
            ReenlazarPorNombre(nuevoObjeto);

        // Si el tag estaba en un hijo pero en la lista esta el padre,
        // usamos el objeto de la lista para que accion y escala coincidan.
        if (nuevoObjeto != null)
        {
            ObjetoMenu elemento = BuscarObjeto(nuevoObjeto);

            if (elemento != null && elemento.objeto != null)
                nuevoObjeto = elemento.objeto.transform;
        }

        objetoActual = nuevoObjeto;

        if (objetoActual != null &&
            !escalasOriginales.ContainsKey(objetoActual))
        {
            escalasOriginales.Add(
                objetoActual,
                objetoActual.localScale
            );
        }
    }

    bool ReenlazarPorNombre(Transform detectado)
    {
        Transform t = detectado;

        while (t != null)
        {
            foreach (ObjetoMenu e in objetos)
            {
                if (e == null || string.IsNullOrEmpty(e.nombreGuardado))
                    continue;

                if (e.nombreGuardado != t.name)
                    continue;

                if (mostrarDebug)
                {
                    string antes = e.objeto == null
                        ? "un objeto destruido o perdido"
                        : "un objeto de la escena '" + e.objeto.scene.name + "'";

                    Debug.LogWarning(
                        "ControladorMouseMenu: '" + t.name +
                        "' (escena '" + t.gameObject.scene.name +
                        "') no era el de la lista; el elemento apuntaba a " +
                        antes + ". Se reenlaza al objeto detectado."
                    );
                }

                Reenlazar(e, t.gameObject);
                return true;
            }

            t = t.parent;
        }

        return false;
    }

    void Reenlazar(ObjetoMenu elemento, GameObject nuevo)
    {
        elemento.objeto = nuevo;

        // Forzar a que la radio se prepare de nuevo con el AudioSource del objeto nuevo.
        elemento.audioSource = null;
        elemento.radioPreparada = false;
        elemento.radioEncendida = false;
        elemento.tiempoInicioRadio = -1;
        elemento.tiempoAcumuladoRadio = 0;
        elemento.ultimoAudio = -1;

        ReconstruirMapa();

        Transform tr = nuevo.transform;

        if (!escalasOriginales.ContainsKey(tr))
            escalasOriginales.Add(tr, tr.localScale);

        if (elemento.usarAudiosAleatorios)
            PrepararRadio(elemento);
    }

    void ActualizarEscalas()
    {
        if (!cambiarEscala)
            return;

        objetosDestruidos.Clear();

        foreach (var elemento in escalasOriginales)
        {
            Transform t = elemento.Key;

            if (t == null)
            {
                objetosDestruidos.Add(elemento.Key);
                continue;
            }

            Vector3 escalaObjetivo = elemento.Value;

            if (t == objetoActual)
                escalaObjetivo *= multiplicadorEscala;

            // unscaledDeltaTime: funciona aunque timeScale sea 0.
            t.localScale = Vector3.Lerp(
                t.localScale,
                escalaObjetivo,
                Mathf.Clamp01(Time.unscaledDeltaTime * velocidadEscala)
            );
        }

        foreach (Transform t in objetosDestruidos)
            escalasOriginales.Remove(t);
    }

    void EjecutarAccion(Transform transformObjeto)
    {
        ObjetoMenu elemento = BuscarObjeto(transformObjeto);
        bool esMascara = EsMascara(transformObjeto);

        // Sonido automatico: si es la mascara y no tiene una radio con audios propios.
        if (esMascara && (elemento == null || !TieneAudios(elemento)))
            ReproducirSonidoMascara(transformObjeto);

        if (elemento == null)
        {
            if (mostrarDebug && !esMascara)
            {
                Debug.LogWarning(
                    "ControladorMouseMenu: '" + transformObjeto.name +
                    "' fue detectado pero no esta en la lista 'objetos'."
                );
            }
            return;
        }

        // Eventos normales.
        elemento.alHacerClick?.Invoke();

        // Radio.
        if (elemento.usarAudiosAleatorios && TieneAudios(elemento))
            ReproducirAudioAleatorio(elemento);
    }

    bool TieneAudios(ObjetoMenu elemento)
    {
        if (elemento == null || !elemento.usarAudiosAleatorios || elemento.audios == null)
            return false;

        foreach (AudioClip c in elemento.audios)
            if (c != null) return true;

        return false;
    }

    bool EsMascara(Transform t)
    {
        if (string.IsNullOrEmpty(nombreObjetoMascara))
            return false;

        string buscado = nombreObjetoMascara.Trim();

        while (t != null)
        {
            if (string.Equals(t.name.Trim(), buscado, StringComparison.OrdinalIgnoreCase))
                return true;

            t = t.parent;
        }

        return false;
    }

    AudioClip ObtenerSonidoMascara()
    {
        // Respaldo en juego compilado: carpeta Resources.
        if (sonidoMascara == null && !string.IsNullOrEmpty(nombreSonidoMascara))
            sonidoMascara = Resources.Load<AudioClip>(nombreSonidoMascara);

        if (sonidoMascara == null && !avisoSonidoMostrado)
        {
            avisoSonidoMostrado = true;
            Debug.LogError(
                "ControladorMouseMenu: no se encontro el audio '" + nombreSonidoMascara +
                "'. Comprueba que el archivo este en el proyecto con ese nombre " +
                "(para builds, ponlo tambien en una carpeta 'Resources')."
            );
        }

        return sonidoMascara;
    }

    void ReproducirSonidoMascara(Transform mascara)
    {
        AudioClip clip = ObtenerSonidoMascara();

        if (clip == null)
            return;

        // AudioSource propio (2D) en un hijo de la mascara, independiente de la radio.
        if (fuenteMascara == null || fuenteMascara.transform.parent != mascara)
        {
            GameObject go = new GameObject("SonidoMascara");
            go.transform.SetParent(mascara, false);

            fuenteMascara = go.AddComponent<AudioSource>();
            fuenteMascara.playOnAwake = false;
            fuenteMascara.spatialBlend = 0f;
            fuenteMascara.ignoreListenerPause = true;
        }

        fuenteMascara.mute = false;
        fuenteMascara.PlayOneShot(clip, volumenMascara);

        if (mostrarDebug)
        {
            Debug.Log(
                "Sonido de la mascara: " + clip.name +
                " | sonando: " + fuenteMascara.isPlaying +
                " | pausaGlobal: " + AudioListener.pause +
                " | volumenGlobal: " + AudioListener.volume +
                " | oyentes en escena: " + ContarOyentes()
            );
        }
    }

    void ReproducirAudioAleatorio(ObjetoMenu elemento)
    {
        if (!elemento.radioPreparada)
            PrepararRadio(elemento);

        if (elemento.audioSource == null ||
            elemento.audios == null ||
            elemento.audios.Length == 0)
        {
            if (mostrarDebug)
                Debug.LogWarning("Radio sin audios configurados.");

            return;
        }

        List<int> disponibles = new List<int>();

        for (int i = 0; i < elemento.audios.Length; i++)
        {
            if (elemento.audios[i] != null)
                disponibles.Add(i);
        }

        if (disponibles.Count == 0)
            return;

        // Evitar repetir consecutivamente.
        if (disponibles.Count > 1)
            disponibles.Remove(elemento.ultimoAudio);

        int indice = disponibles[
            UnityEngine.Random.Range(0, disponibles.Count)
        ];

        AudioClip cancion = elemento.audios[indice];

        // Reanudar el reloj virtual al encender.
        if (!elemento.radioEncendida)
        {
            elemento.tiempoInicioRadio =
                AudioSettings.dspTime;

            elemento.radioEncendida = true;
        }

        double tiempoTranscurrido =
            elemento.tiempoAcumuladoRadio +
            (AudioSettings.dspTime -
             elemento.tiempoInicioRadio);

        double duracion = cancion.length;

        float posicion = 0f;

        if (duracion > 0)
        {
            if (elemento.repetirCanciones)
            {
                posicion = (float)(
                    tiempoTranscurrido % duracion
                );
            }
            else
            {
                posicion = (float)Math.Min(
                    tiempoTranscurrido,
                    Math.Max(0, duracion - 0.05)
                );
            }
        }

        AudioSource fuente = elemento.audioSource;

        fuente.Stop();
        fuente.clip = cancion;
        fuente.loop = elemento.repetirCanciones;
        fuente.volume = elemento.volumen;

        // Reproducir desde la posicion virtual.
        fuente.time = posicion;
        fuente.Play();

        elemento.ultimoAudio = indice;

        if (mostrarDebug)
        {
            Debug.Log(
                "Radio encendida: " + elemento.objeto.name +
                " | Cancion: " + cancion.name +
                " | Tiempo: " +
                posicion.ToString("F2") + "s" +
                " | sonando: " + fuente.isPlaying +
                " | pausaGlobal: " + AudioListener.pause +
                " | volumenGlobal: " + AudioListener.volume +
                " | oyentes en escena: " + ContarOyentes()
            );
        }
    }

    void ApagarRadio(ObjetoMenu elemento)
    {
        if (!elemento.radioEncendida)
            return;

        // Guardar tiempo antes de apagar.
        if (elemento.tiempoInicioRadio >= 0)
        {
            elemento.tiempoAcumuladoRadio +=
                AudioSettings.dspTime -
                elemento.tiempoInicioRadio;
        }

        elemento.tiempoInicioRadio = -1;
        elemento.radioEncendida = false;

        if (elemento.audioSource != null)
        {
            elemento.audioSource.Stop();
            elemento.audioSource.volume = 0f;
        }

        if (mostrarDebug)
        {
            Debug.Log(
                "Radio apagada: " +
                (elemento.objeto != null ? elemento.objeto.name : "(objeto destruido)")
            );
        }
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;

        // Restaurar escala original.
        foreach (var elemento in escalasOriginales)
        {
            if (elemento.Key != null)
            {
                elemento.Key.localScale = elemento.Value;
            }
        }

        objetoActual = null;
        objetoPresionado = null;
        clickMantenido = false;

        // Apagar radios.
        foreach (ObjetoMenu elemento in objetos)
        {
            if (!elemento.usarAudiosAleatorios)
                continue;

            if (elemento.radioEncendida)
                ApagarRadio(elemento);
        }
    }
}