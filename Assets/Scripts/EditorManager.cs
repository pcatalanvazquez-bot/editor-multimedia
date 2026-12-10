using UnityEngine;
using System.Collections.Generic;

public class EditorManager : MonoBehaviour
{
    // Estados de nuestra máquina de estados
    public enum Estado { Libre, Colocando, Seleccionado }

    public Estado estadoActual = Estado.Libre;

    // Lista de objetos disponibles
    public List<InventoryItem> inventario = new List<InventoryItem>();

    // Referencias
    public LayerMask suelo;
    public UIManager ui;

    // Objeto que estamos utilizando
    GameObject objetoActual;
    int indiceActual;

    void Update()
    {
        // Comportamiento según el estado actual
        switch (estadoActual)
        {
            case Estado.Libre:
                SeleccionarObjeto();
                break;

            case Estado.Colocando:
                MoverObjeto();
                break;

            case Estado.Seleccionado:
                break;
        }

        // Rotar el objeto seleccionado con Q y E
        if (estadoActual == Estado.Seleccionado && objetoActual != null)
        {
            if (Input.GetKeyDown(KeyCode.Q))
                objetoActual.transform.Rotate(0, -90, 0);

            if (Input.GetKeyDown(KeyCode.E))
                objetoActual.transform.Rotate(0, 90, 0);
        }
    }

    // Seleccionar un prefab desde el inventario
    public void SeleccionarPrefab(int indice)
    {
        if (inventario[indice].cantidad <= 0) return;

        indiceActual = indice;
        objetoActual = Instantiate(inventario[indice].prefab);

        objetoActual.GetComponent<ObjetoEditor>().indiceInventario = indice;

        estadoActual = Estado.Colocando;
    }

    // Mover el objeto siguiendo el ratón
    void MoverObjeto()
    {
        Ray rayo = Camera.main.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(rayo, out RaycastHit hit, 1000, suelo))
            objetoActual.transform.position = hit.point;

        // Clic para confirmar la colocación
        if (Input.GetMouseButtonDown(0) && !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
        {
            inventario[indiceActual].cantidad--;

            objetoActual = null;
            estadoActual = Estado.Libre;

            ui.ActualizarInventario();
        }
    }

    // Seleccionar objetos que ya están colocados
    void SeleccionarObjeto()
    {
        if (!Input.GetMouseButtonDown(0)) return;

        if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;

        Ray rayo = Camera.main.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(rayo, out RaycastHit hit))
        {
            ObjetoEditor objeto = hit.collider.GetComponentInParent<ObjetoEditor>();

            if (objeto != null)
            {
                objetoActual = objeto.gameObject;
                indiceActual = objeto.indiceInventario;

                estadoActual = Estado.Seleccionado;
                ui.MostrarAcciones(true);
            }
        }
    }

    // Activar el movimiento del objeto seleccionado
    public void ActivarMover()
    {
        if (objetoActual == null) return;

        estadoActual = Estado.Colocando;
        ui.MostrarAcciones(false);
    }

    // Rotar el objeto seleccionado
    public void RotarObjeto()
    {
        if (objetoActual != null)
            objetoActual.transform.Rotate(0, 90, 0);
    }

    // Recoger el objeto y devolverlo al inventario
    public void RecogerObjeto()
    {
        if (objetoActual == null) return;

        inventario[indiceActual].cantidad++;

        Destroy(objetoActual);
        objetoActual = null;

        estadoActual = Estado.Libre;

        ui.MostrarAcciones(false);
        ui.ActualizarInventario();
    }
}
