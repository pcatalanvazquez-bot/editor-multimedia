
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public EditorManager editor;

    // Contenedor de los botones del inventario
    public Transform lista;

    // Prefab del botón
    public Button botonPrefab;

    // Panel con los botones de acciones
    public GameObject panelAcciones;

    void Start()
    {
        ActualizarInventario();
        MostrarAcciones(false);
    }

    // Crear los botones automáticamente
    public void ActualizarInventario()
    {
        foreach (Transform hijo in lista)
            Destroy(hijo.gameObject);

        for (int i = 0; i < editor.inventario.Count; i++)
        {
            int indice = i;

            Button boton = Instantiate(botonPrefab, lista);

            boton.GetComponentInChildren<Text>().text =
                editor.inventario[i].nombre + " (" +
                editor.inventario[i].cantidad + ")";

            boton.onClick.AddListener(() =>
                editor.SeleccionarPrefab(indice));
        }
    }

    // Mostrar u ocultar los botones de acciones
    public void MostrarAcciones(bool mostrar)
    {
        panelAcciones.SetActive(mostrar);
    }
}
