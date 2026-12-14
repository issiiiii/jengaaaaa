using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public class NewEmptyCSharpScript : MonoBehaviour
{
    [SerializeField] float springStrength = 100f;
    [SerializeField] float damping = 20f;
    [SerializeField] float maxForce = 27f;
    [SerializeField] float maxSpeed = 3f;

    Rigidbody body;
    BoxCollider box;
    PhysicsMaterial originalMaterial, slidingMaterial;
    bool extracting;
    Vector3 axis, start, mouseStart;
    Vector2 screenAxis;
    float pixelsPerUnit;
    readonly Collider[] contacts = new Collider[32];
    RigidbodyConstraints originalConstraints;
    bool originalGravity;
    Camera view;
    Plane dragPlane;
    Vector3 offset, target;
    public static NewEmptyCSharpScript Held { get; private set; }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        box = GetComponent<BoxCollider>();
        slidingMaterial = new PhysicsMaterial("Sliding block")
        {
            staticFriction = 0.025f,
            dynamicFriction = 0.02f,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.solverIterations = 12;
        body.solverVelocityIterations = 4;
        body.maxDepenetrationVelocity = 1.5f;
    }

    void OnMouseDown()
    {
        if (!CameraController.Playing || Held || Input.GetMouseButton(1)) return;
        view = Camera.main;
        if (!view) return;
        // つかんだ瞬間の画面と平行な平面上で動かす
        dragPlane = new Plane(view.transform.forward, body.position);
        Ray ray = view.ScreenPointToRay(Input.mousePosition);
        if (!dragPlane.Raycast(ray, out float distance)) return;
        Held = this;
        target = body.position;
        offset = target - ray.GetPoint(distance);
        originalMaterial = box.sharedMaterial;
        extracting = HasBlockAbove();
        if (extracting)
        {
            box.sharedMaterial = slidingMaterial;
            SetExtractionAxis();
        }
        originalGravity = body.useGravity;
        originalConstraints = body.constraints;
        body.useGravity = false;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.freezeRotation = true;
    }

    void SetExtractionAxis()
    {
        start = body.position;
        mouseStart = Input.mousePosition;
        axis = transform.right;
        Vector3 screen = view.WorldToScreenPoint(start);
        pixelsPerUnit = Mathf.Max(1f, Vector3.Distance(screen,
            view.WorldToScreenPoint(start + view.transform.right)));
        Vector2 projected = view.WorldToScreenPoint(start + axis * .25f) - screen;
        // 端面を正面から見ているときは下ドラッグで手前へ引く
        if (Mathf.Abs(Vector3.Dot(axis, view.transform.forward)) > .8f ||
            projected.magnitude < pixelsPerUnit * .08f)
        {
            if (Vector3.Dot(axis, view.transform.position - start) < 0f) axis = -axis;
            screenAxis = Vector2.down;
        }
        else screenAxis = projected.normalized;
    }

    bool HasBlockAbove()
    {
        Vector3 half = Vector3.Scale(box.size, transform.lossyScale) * .5f;
        Vector3 probe = transform.TransformPoint(box.center) + transform.up * (half.y + .035f);
        int count = Physics.OverlapBoxNonAlloc(probe, new Vector3(half.x, .055f, half.z),
            contacts, transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider other = contacts[i];
            if (other != box && other.attachedRigidbody &&
                Vector3.Dot(other.bounds.center - box.bounds.center, transform.up) > half.y)
                return true;
        }
        return false;
    }

    void TryQuarterTurn()
    {
        // 回転の途中で角が隣のブロックに入り込む場合も、向きは元のままにする。
        Vector3 scale = transform.lossyScale;
        Vector3 half = Vector3.Scale(box.size, scale) * .5f - Vector3.one * .002f;
        Vector3 localCenter = Vector3.Scale(box.center, scale);
        Quaternion initial = body.rotation;
        for (int angle = 2; angle <= 90; angle += 2)
        {
            Quaternion rotation = Quaternion.AngleAxis(angle, Vector3.up) * initial;
            Vector3 center = body.position + rotation * localCenter;
            int count = Physics.OverlapBoxNonAlloc(center, half, contacts, rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (contacts[i].attachedRigidbody != body) return;
        }
        body.rotation = Quaternion.AngleAxis(90f, Vector3.up) * initial;
    }

    // カメラの移動後に呼び、視点操作のマウス移動をブロックに伝えない
    public void UpdateDrag(bool adjustingView)
    {
        if (Held != this) return;
        if (!extracting && Input.GetKeyDown(KeyCode.Space)) TryQuarterTurn();
        Ray ray = view.ScreenPointToRay(Input.mousePosition);
        if (adjustingView)
        {
            target = body.position;
            if (extracting) SetExtractionAxis();
            dragPlane = new Plane(view.transform.forward, target);
            if (dragPlane.Raycast(ray, out float depth)) offset = target - ray.GetPoint(depth);
            return;
        }
        if (extracting)
        {
            if (HasBlockAbove())
            {
                float travel = Vector2.Dot(Input.mousePosition - mouseStart, screenAxis) / pixelsPerUnit;
                target = start + axis * (travel * 1.5f);
                return;
            }

            // 抜けた地点から通常のドラッグに切り替え、奥行きの急変を防ぐ
            extracting = false;
            box.sharedMaterial = originalMaterial;
            target = body.position;
            dragPlane = new Plane(view.transform.forward, target);
            if (dragPlane.Raycast(ray, out float d)) offset = target - ray.GetPoint(d);
            return;
        }
        if (dragPlane.Raycast(ray, out float distance))
            target = ray.GetPoint(distance) + offset;
    }

    void FixedUpdate()
    {
        if (Held != this) return;
        // 目標との距離が大きくても、押す力と追従速度を制限する
        Vector3 pull = (target - body.position) * springStrength;
        pull = Vector3.ClampMagnitude(pull, maxSpeed * damping);
        Vector3 force = pull - body.linearVelocity * damping;
        body.AddForce(Vector3.ClampMagnitude(force, maxForce));
    }

    void Release()
    {
        if (Held != this) return;
        Held = null;
        box.sharedMaterial = originalMaterial;
        extracting = false;
        body.constraints = originalConstraints;
        body.useGravity = originalGravity;
        // 投げずに置く操作を優先
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.WakeUp();
    }

    void OnDestroy() { if (slidingMaterial) Destroy(slidingMaterial); }
    void OnMouseUp() => Release();
    void OnDisable() => Release();
    void OnApplicationFocus(bool focused) { if (!focused) Release(); }
}
