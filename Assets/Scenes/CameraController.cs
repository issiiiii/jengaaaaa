using UnityEngine;

public class CameraController : MonoBehaviour
{
    public static bool Playing { get; private set; }

    Vector3 startPosition;
    void Awake() { Playing = false; }

    public float sensitivityX = 5f;
    public float sensitivityY = 0.5f;
    private float followSpeed = 3f;
    private float zoomSpeed = 5f;
    private float minDistance = 0.4f;
    public Collider floorCollider;
    private float floorY;
    private Collider[] blockColliders;

    private Vector3 center = new Vector3(0, 2, 0);

    void Start()
    {
        NewEmptyCSharpScript[] blocks = FindObjectsByType<NewEmptyCSharpScript>();
        blockColliders = new Collider[blocks.Length];
        for (int i = 0; i < blocks.Length; i++)
        {
            blockColliders[i] = blocks[i].GetComponent<Collider>();
        }
        floorY = floorCollider.transform.position.y;
        startPosition = transform.position;
        var presentation = gameObject.AddComponent<TowerPresentation>();
        presentation.Setup(blocks, floorCollider, floorY);
        transform.position = new Vector3(5f, 5.6f, -7f);
        transform.LookAt(center);
    }

    void Update()
    {
        if (!Playing)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                Playing = true;
                transform.position = startPosition;
                transform.LookAt(center);
            }
            return;
        }

        if (Input.GetMouseButton(1))
        {
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");
            transform.Translate(0, mouseY * sensitivityY, 0, Space.World);
            transform.RotateAround(center, Vector3.up, mouseX * sensitivityX);
        }
        
        float zoom = Input.GetAxis("Mouse ScrollWheel") * zoomSpeed;
        transform.position += transform.forward * GetDistance(zoom);
    }

    void LateUpdate()
    {
        if (!Playing) return;
        var held = NewEmptyCSharpScript.Held;
        if (held)
        {
            // 保持中はタワーの注視点を固定し、手動操作だけ反映
            transform.LookAt(center);
            held.UpdateDrag(Input.GetMouseButton(1) || Input.GetAxis("Mouse ScrollWheel") != 0f);
            return;
        }
        if (blockColliders.Length == 0)
        {
            return;
        }

        float height = GetMaxHeight() - floorY;
        float targetY = floorY + height / 2f;

        center.y = Mathf.Lerp(center.y, targetY, Time.deltaTime * followSpeed);
        transform.LookAt(center);
    }

    float GetMaxHeight()
    {
        float maxY = float.NegativeInfinity;
        foreach(Collider col in blockColliders)
        {
            maxY = Mathf.Max(maxY, col.bounds.max.y);
        }

        return maxY;
    }

    float GetDistance(float zoom)
    {
        if (zoom <= 0f)
        {
            return zoom;
        }
        RaycastHit hit;
        if (Physics.Raycast(transform.position, transform.forward, out hit))
        {
            float ableDistance = Mathf.Clamp(hit.distance - minDistance, 0f, zoom);
            return ableDistance;
        }
        return zoom;
    }
}
