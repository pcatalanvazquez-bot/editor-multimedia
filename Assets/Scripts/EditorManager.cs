using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

public class EditorManager : MonoBehaviour
{
    // ---------- Se asignan en el Inspector ----------
    public List<InventoryItem> inventario = new List<InventoryItem>();
    public LayerMask capaSuelo;                   // Layer SOLO del suelo
    public float alturaSuelo = 0;                 // Respaldo si no se detecta el suelo
    public UIManager ui;
    public Color colorValido = Color.green;       // Se puede colocar
    public Color colorInvalido = Color.red;       // Choca con otro objeto
    public Color colorSeleccion = Color.yellow;   // Objeto seleccionado

    // ---------- Estado interno ----------
    GameObject objeto;              // Objeto seleccionado o en colocación
    ObjetoEditor datos;             // Su script ObjetoEditor
    bool colocando, nuevo;
    Vector3 posAnterior;
    float altura;
    Renderer[] rends;
    MaterialPropertyBlock bloque;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Cancelar();

        if (colocando) { Mover(); return; }

        if (Input.GetMouseButtonDown(0) && !SobreUI()) Seleccionar();
    }

    // ---------- Auxiliares ----------
    Ray Rayo() => Camera.main.ScreenPointToRay(Input.mousePosition);

    // True solo si el ratón está sobre un botón u otro control interactivo
    bool SobreUI()
    {
        if (EventSystem.current == null) return false;

        var p = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        var r = new List<RaycastResult>();
        EventSystem.current.RaycastAll(p, r);

        foreach (var h in r)
            if (h.gameObject.GetComponentInParent<Selectable>()) return true;

        return false;
    }

    bool PuntoSuelo(out Vector3 punto)
    {
        Ray rayo = Rayo();

        if (Physics.Raycast(rayo, out RaycastHit hit, 1000, capaSuelo))
        {
            punto = hit.point;
            return true;
        }

        Plane plano = new Plane(Vector3.up, new Vector3(0, alturaSuelo, 0));
        if (plano.Raycast(rayo, out float d))
        {
            punto = rayo.GetPoint(d);
            return true;
        }

        punto = Vector3.zero;
        return false;
    }

    // Tiñe los renderers actuales; con null vuelve al color normal
    void Pintar(Color? c)
    {
        if (rends == null) return;
        if (bloque == null) bloque = new MaterialPropertyBlock();

        foreach (Renderer r in rends)
        {
            if (!r) continue;

            if (c == null) { r.SetPropertyBlock(null); continue; }

            r.GetPropertyBlock(bloque);
            bloque.SetColor("_BaseColor", c.Value);  // URP / HDRP
            bloque.SetColor("_Color", c.Value);      // Built-in
            r.SetPropertyBlock(bloque);
        }
    }

    // ---------- Selección ----------

    // Cambia el objeto seleccionado (null = deseleccionar) y gestiona el color amarillo
    void Elegir(ObjetoEditor d)
    {
        // Quita el color del objeto anterior
        if (objeto)
        {
            rends = objeto.GetComponentsInChildren<Renderer>();
            Pintar(null);
        }

        datos = d;
        objeto = d ? d.gameObject : null;

        // Pone el color de selección al nuevo
        if (objeto)
        {
            rends = objeto.GetComponentsInChildren<Renderer>();
            Pintar(colorSeleccion);
        }
        else rends = null;

        ui.Acciones(objeto != null);
    }

    // Clic en la escena: busca un ObjetoEditor bajo el ratón
    void Seleccionar()
    {
        RaycastHit[] impactos = Physics.RaycastAll(Rayo(), 1000);
        System.Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));

        ObjetoEditor encontrado = null;
        foreach (RaycastHit hit in impactos)
        {
            encontrado = hit.collider.GetComponentInParent<ObjetoEditor>();
            if (encontrado) break;
        }

        Debug.Log(encontrado ? "Seleccionado: " + encontrado.name : "Clic en vacío (nada seleccionado)");
        Elegir(encontrado);
    }

    // ---------- Colocar un objeto nuevo ----------
    public void SeleccionarPrefab(int i)
    {
        if (inventario[i].cantidad <= 0)
        {
            Debug.LogWarning("Sin cantidad: " + inventario[i].nombre);
            return;
        }

        if (!inventario[i].prefab)
        {
            Debug.LogError("El prefab de '" + inventario[i].nombre + "' está vacío o es un objeto de la escena.");
            return;
        }

        Elegir(null);   // Quita la selección actual

        objeto = Instantiate(inventario[i].prefab);
        datos = objeto.GetComponent<ObjetoEditor>();

        if (!datos)
        {
            Debug.LogError("Falta ObjetoEditor en el prefab: " + inventario[i].nombre);
            Destroy(objeto);
            objeto = null;
            return;
        }

        datos.indiceInventario = i;
        nuevo = true;
        Empezar();
    }

    void Empezar()
    {
        Collider c = objeto.GetComponentInChildren<Collider>();
        altura = c ? objeto.transform.position.y - c.bounds.min.y : 0;
        rends = objeto.GetComponentsInChildren<Renderer>();
        colocando = true;
        ui.Colocando(true);
    }

    // El objeto sigue al ratón: verde si se puede, rojo si choca
    void Mover()
    {
        if (!PuntoSuelo(out Vector3 punto)) return;

        objeto.transform.position = punto + Vector3.up * altura;
        Physics.SyncTransforms();

        bool libre = SinColision();
        Pintar(libre ? colorValido : colorInvalido);

        if (Input.GetMouseButtonDown(0) && !SobreUI() && libre)
        {
            if (nuevo) inventario[datos.indiceInventario].cantidad--;

            colocando = nuevo = false;
            Pintar(colorSeleccion);   // Queda seleccionado (amarillo)
            ui.ActualizarInventario();
            ui.Colocando(false);
            ui.Acciones(true);
        }
    }

    bool SinColision()
    {
        foreach (Collider c in objeto.GetComponentsInChildren<Collider>())
        {
            if (c.isTrigger) continue;

            foreach (Collider o in Physics.OverlapBox(c.bounds.center, c.bounds.extents * 0.98f))
                if (!o.transform.IsChildOf(objeto.transform) && o.GetComponentInParent<ObjetoEditor>())
                    return false;
        }
        return true;
    }

    // ---------- Botones del panel de acciones ----------
    public void ActivarMover()
    {
        Debug.Log("Mover pulsado. Objeto: " + (objeto ? objeto.name : "ninguno"));
        if (!objeto) return;

        posAnterior = objeto.transform.position;
        nuevo = false;
        Empezar();
    }

    public void RotarObjeto()
    {
        Debug.Log("Rotar pulsado. Objeto: " + (objeto ? objeto.name : "ninguno"));
        if (!objeto) return;

        Quaternion antes = objeto.transform.rotation;
        objeto.transform.Rotate(0, 90, 0);
        Physics.SyncTransforms();
        if (!SinColision()) objeto.transform.rotation = antes;
    }

    public void RecogerObjeto()
    {
        Debug.Log("Recoger pulsado. Objeto: " + (objeto ? objeto.name : "ninguno"));
        if (!objeto) return;

        inventario[datos.indiceInventario].cantidad++;
        Destroy(objeto);
        objeto = null;
        datos = null;
        rends = null;
        ui.ActualizarInventario();
        ui.Acciones(false);
    }

    // Escape mientras se coloca
    void Cancelar()
    {
        if (!colocando) return;

        if (nuevo)
        {
            Destroy(objeto);
            objeto = null;
            datos = null;
            rends = null;
        }
        else
        {
            objeto.transform.position = posAnterior;
            Pintar(colorSeleccion);
        }

        colocando = false;
        ui.Colocando(false);
        ui.Acciones(objeto != null);
    }
}