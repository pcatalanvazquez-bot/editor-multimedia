using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public EditorManager editor;         // Objeto con EditorManager (GameManager)
    public GameObject panelInventario;   // PanelInventario
    public GameObject panelAcciones;     // PanelAcciones (con los 3 botones dentro)
    public Transform lista;              // PanelInventario (con Vertical Layout Group)
    public Button botonPrefab;           // BotonItem (prefab desde Project)

    bool inventarioAbierto = true;
    bool accionesVisibles;
    bool colocando;

    readonly List<GameObject> botones = new List<GameObject>();

    void Start()
    {
        ConectarAcciones();
        ActualizarInventario();
        Refrescar();
    }

    // Busca los botones dentro de PanelAcciones por su nombre y los conecta
    void ConectarAcciones()
    {
        // true = incluye también los objetos desactivados
        foreach (Button b in panelAcciones.GetComponentsInChildren<Button>(true))
        {
            string n = b.name.ToLower();

            if (n.Contains("mover")) Conectar(b, editor.ActivarMover);
            else if (n.Contains("rotar")) Conectar(b, editor.RotarObjeto);
            else if (n.Contains("recoger")) Conectar(b, editor.RecogerObjeto);
        }
    }

    void Conectar(Button b, UnityEngine.Events.UnityAction accion)
    {
        b.onClick.RemoveAllListeners();   // Evita duplicados por código
        b.onClick.AddListener(accion);
        Debug.Log("Botón conectado: " + b.name);
    }

    // Aplica el estado a los paneles (el botón de alternar nunca se toca)
    void Refrescar()
    {
        panelInventario.SetActive(inventarioAbierto && !colocando);
        panelAcciones.SetActive(accionesVisibles && !colocando);
    }

    public void Colocando(bool valor) { colocando = valor; Refrescar(); }
    public void Acciones(bool valor) { accionesVisibles = valor; Refrescar(); }
    public void AlternarInventario() { inventarioAbierto = !inventarioAbierto; Refrescar(); }

    // Recrea los botones del inventario (solo destruye los que creó él)
    public void ActualizarInventario()
    {
        if (!botonPrefab)
        {
            Debug.LogError("botonPrefab está vacío o es un objeto de la escena.");
            return;
        }

        foreach (GameObject g in botones)
            if (g) { g.SetActive(false); Destroy(g); }
        botones.Clear();

        for (int i = 0; i < editor.inventario.Count; i++)
        {
            int indice = i;
            Button b = Instantiate(botonPrefab, lista);
            b.gameObject.SetActive(true);
            botones.Add(b.gameObject);

            TMP_Text t = b.GetComponentInChildren<TMP_Text>();
            if (t) t.text = $"{editor.inventario[i].nombre} ({editor.inventario[i].cantidad})";

            b.onClick.AddListener(() => editor.SeleccionarPrefab(indice));
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)lista);
    }
}