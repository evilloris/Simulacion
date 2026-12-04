
#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

public static class GenerarMenuBoard
{
    const string Base = "Assets/MenuBoard";

    [MenuItem(
        "Herramientas/Menu Board/Crear escena desde area52_final FBX")]
    public static void Crear()
    {
        string[] ids =
            AssetDatabase.FindAssets("area52_final t:Model");

        string ruta = ids
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p =>
                p.EndsWith("area52_final.fbx"));

        if (string.IsNullOrEmpty(ruta))
        {
            EditorUtility.DisplayDialog(
                "Menu Board",
                "No se encuentra area52_final.fbx en Assets.",
                "OK");

            return;
        }

        GameObject prefab =
            AssetDatabase.LoadAssetAtPath<GameObject>(ruta);

        if (prefab == null)
        {
            Debug.LogError("No se pudo importar el FBX.");
            return;
        }

        EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            NewSceneMode.Single);

        GameObject modelo =
            (GameObject)PrefabUtility.InstantiatePrefab(prefab);

        modelo.name = "Area52_Original";

        Transform board =
            Encontrar(modelo.transform, "board");

        if (board == null)
        {
            Debug.LogError(
                "No se encontro objeto 'board' dentro del FBX.");
            return;
        }

        Renderer rend = board.GetComponent<Renderer>();

        if (rend == null)
            rend = board.GetComponentInChildren<Renderer>();

        if (rend == null)
        {
            Debug.LogError(
                "El objeto board no tiene Renderer.");
            return;
        }

        Bounds b = rend.bounds;

        Vector3 normal =
            b.size.x <= b.size.y && b.size.x <= b.size.z
                ? Vector3.right
                : b.size.y <= b.size.z
                    ? Vector3.up
                    : Vector3.forward;

        Renderer renderizadorModelo =
            modelo.GetComponentInChildren<Renderer>();

        Vector3 haciaCentro =
            renderizadorModelo != null
                ? renderizadorModelo.bounds.center - b.center
                : -normal;

        if (Vector3.Dot(normal, haciaCentro) < 0)
            normal = -normal;

        Vector3 up =
            Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > .85f
                ? Vector3.forward
                : Vector3.up;

        Vector3 right =
            Vector3.Cross(up, normal).normalized;

        up = Vector3.Cross(normal, right).normalized;

        float ancho =
            Mathf.Abs(right.x) * b.size.x +
            Mathf.Abs(right.y) * b.size.y +
            Mathf.Abs(right.z) * b.size.z;

        float alto =
            Mathf.Abs(up.x) * b.size.x +
            Mathf.Abs(up.y) * b.size.y +
            Mathf.Abs(up.z) * b.size.z;

        float espesor =
            Mathf.Abs(normal.x) * b.size.x +
            Mathf.Abs(normal.y) * b.size.y +
            Mathf.Abs(normal.z) * b.size.z;

        float lado =
            Mathf.Min(ancho / 3.8f, alto / 1.7f);

        Vector3 centro =
            b.center +
            normal * (
                espesor * .5f +
                Mathf.Max(.005f, lado * .015f));

        GameObject notas =
            new GameObject("PostIts_Board");

        notas.transform.position = centro;
        notas.transform.rotation =
            Quaternion.LookRotation(normal, up);

        GameObject jugar = CrearNota(
            notas.transform,
            "JUGAR",
            new Color(1f, .87f, .40f),
            -1.12f * lado,
            lado);

        GameObject opciones = CrearNota(
            notas.transform,
            "OPCIONES",
            new Color(.58f, .88f, .88f),
            0,
            lado);

        GameObject salir = CrearNota(
            notas.transform,
            "SALIR",
            new Color(1f, .65f, .68f),
            1.12f * lado,
            lado);

        GameObject configuracion =
            new GameObject("ConfiguracionJuego");

        configuracion.AddComponent<ConfiguracionJuego>();

        GameObject camObj =
            new GameObject("CamaraMenu");

        Camera cam = camObj.AddComponent<Camera>();

        cam.tag = "MainCamera";
        cam.fieldOfView = 52f;

        camObj.AddComponent<AudioListener>();

        camObj.transform.position =
            centro +
            normal * Mathf.Max(2.2f, ancho * 1.45f);

        camObj.transform.LookAt(centro, up);

        GameObject luz =
            new GameObject("LuzMenu");

        Light light = luz.AddComponent<Light>();

        light.type = LightType.Point;
        light.range = Mathf.Max(8f, ancho * 4f);
        light.intensity = 2f;

        luz.transform.position =
            centro +
            normal * Mathf.Max(1.2f, ancho * .65f) +
            up * 1f;

        RenderSettings.ambientLight =
            new Color(.42f, .45f, .52f);

        GameObject menuObj =
            new GameObject("MenuBoardController");

        MenuBoardController menu =
            menuObj.AddComponent<MenuBoardController>();

        menu.camara = cam;

        menu.objetoJugar = jugar;
        menu.objetoOpciones = opciones;
        menu.objetoSalir = salir;

        GameObject panel =
            new GameObject("PanelOpcionesGUI");

        OpcionesBoardGUI gui =
            panel.AddComponent<OpcionesBoardGUI>();

        gui.menu = menu;
        menu.controladorOpciones = gui;

        panel.SetActive(false);

        System.IO.Directory.CreateDirectory(
            Base + "/Scenes");

        EditorSceneManager.SaveScene(
            SceneManager.GetActiveScene(),
            Base + "/Scenes/MenuBoard.unity");

        Selection.activeGameObject = notas;
        EditorGUIUtility.PingObject(notas);

        Debug.Log(
            "Menu 3D generado correctamente. " +
            "Los objetos estan conectados al controlador.");
    }

    private static Transform Encontrar(
        Transform raiz,
        string nombre)
    {
        if (raiz.name.ToLowerInvariant().Contains(nombre))
            return raiz;

        foreach (Transform hijo in raiz)
        {
            Transform resultado =
                Encontrar(hijo, nombre);

            if (resultado != null)
                return resultado;
        }

        return null;
    }

    private static GameObject CrearNota(
        Transform padre,
        string titulo,
        Color color,
        float x,
        float lado)
    {
        GameObject nota =
            GameObject.CreatePrimitive(PrimitiveType.Quad);

        nota.name = "PostIt_" + titulo;

        nota.transform.SetParent(padre, false);

        nota.transform.localPosition =
            new Vector3(x, 0, 0);

        nota.transform.localScale =
            new Vector3(lado, lado, 1);

        Shader shader =
            Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Standard");

        if (shader == null)
        {
            Debug.LogError(
                "No se encontro un shader compatible.");
            return nota;
        }

        Material material = new Material(shader);

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        else
            material.color = color;

        nota.GetComponent<Renderer>().sharedMaterial =
            material;

        // GameObject.CreatePrimitive ya incluye
        // un MeshCollider para detectar el mouse.

        GameObject letras =
            new GameObject("Texto_" + titulo);

        letras.transform.SetParent(nota.transform, false);

        letras.transform.localPosition =
            new Vector3(0, 0, -.02f);

        letras.transform.localRotation =
            Quaternion.identity;

        TextMesh texto =
            letras.AddComponent<TextMesh>();

        texto.text = titulo;
        texto.anchor = TextAnchor.MiddleCenter;
        texto.alignment = TextAlignment.Center;
        texto.fontSize = 70;
        texto.characterSize = .012f;
        texto.color = new Color(.15f, .14f, .13f);

        letras.transform.localScale = Vector3.one;

        return nota;
    }
}

#endif
