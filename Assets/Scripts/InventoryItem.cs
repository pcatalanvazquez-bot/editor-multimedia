using UnityEngine;

[System.Serializable]
public class InventoryItem
{
    // Nombre que aparecerá en el inventario
    public string nombre;

    // Prefab que queremos colocar
    public GameObject prefab;

    // Cantidad disponible
    public int cantidad = 1;
}
