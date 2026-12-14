using UnityEngine;
using System.Collections.Generic;

public class TowerPresentation : MonoBehaviour
{
    readonly List<Object> generated = new List<Object>();
    Camera view;
    Font font;
    Transform floor;
    float floorY;
    readonly HashSet<Vector2Int> tiles = new HashSet<Vector2Int>();
    NewEmptyCSharpScript[] blocks;

    T Keep<T>(T item) where T : Object { generated.Add(item); return item; }

    public void Setup(NewEmptyCSharpScript[] pieces, Collider terrain, float y)
    {
        blocks = pieces;
        floorY = y;
        view = GetComponent<Camera>();
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color32(189,207,202,255);
        font = Keep(Font.CreateDynamicFontFromOSFont(
            new[] {"Yu Gothic", "Meiryo", "MS Gothic", "Arial"}, 40));

        Material source = blocks[0].GetComponent<MeshRenderer>().sharedMaterial;
        Mesh cube = Keep(Instantiate(blocks[0].GetComponent<MeshFilter>().sharedMesh));
        // 長い面と木口に、それぞれ別の領域を割り当てる
        Vector3[] vertices = cube.vertices, normals = cube.normals;
        Vector2[] uv = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 p = vertices[i] + Vector3.one * .5f;
            bool end = Mathf.Abs(normals[i].x) > .5f;
            uv[i] = new Vector2(end ? .75f + p.z * .25f : p.x * .75f,
                Mathf.Abs(normals[i].y) > .5f ? p.z : p.y);
        }
        cube.uv = uv;
        Material[] woods = new Material[4];
        for (int i = 0; i < woods.Length; i++)
        {
            woods[i] = Keep(new Material(source));
            woods[i].mainTexture = Keep(Wood(i));
            woods[i].color = Color.white * (1f - i * .045f);
            woods[i].SetFloat("_Smoothness", .21f);
        }
        foreach (var piece in blocks)
        {
            Vector3 p = piece.transform.position;
            int index = Mathf.RoundToInt(p.x + p.z + 2 * p.y + 8) % 4;
            piece.GetComponent<MeshFilter>().sharedMesh = cube;
            piece.GetComponent<MeshRenderer>().sharedMaterial = woods[index];
        }

        terrain.enabled = false;
        terrain.GetComponent<Terrain>().enabled = false;
        var plane = Keep(GameObject.CreatePrimitive(PrimitiveType.Plane));
        plane.name = "Table surface";
        plane.GetComponent<Collider>().enabled = false;
        floor = plane.transform;
        floor.localScale = Vector3.one * (view.farClipPlane * .3f);
        var mat = Keep(new Material(source));
        mat.color = new Color32(114, 147, 142, 255);
        mat.SetFloat("_Smoothness", .08f);
        plane.GetComponent<MeshRenderer>().sharedMaterial = mat;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .016f;
        RenderSettings.fogColor = view.backgroundColor;
        ExtendFloor();
        LateUpdate();
    }

    // 見える床はカメラを追従。物理用の床はブロックの進む先に追加して固定する。
    void ExtendFloor()
    {
        const int size = 128;
        foreach (var piece in blocks)
        {
            Vector3 p = piece.transform.position;
            int x = Mathf.RoundToInt(p.x / size), z = Mathf.RoundToInt(p.z / size);
            for (int i = x - 1; i <= x + 1; i++)
            for (int j = z - 1; j <= z + 1; j++)
            {
                if (!tiles.Add(new Vector2Int(i,j))) continue;
                var tile = Keep(new GameObject("Floor collider"));
                tile.transform.position = new Vector3(i * size, floorY - .5f, j * size);
                tile.AddComponent<BoxCollider>().size = new Vector3(size, 1, size);
            }
        }
    }

    void FixedUpdate() => ExtendFloor();

    void LateUpdate()
    {
        floor.position = new Vector3(transform.position.x, floorY, transform.position.z);
        Rect viewport = CameraController.Playing ? new Rect(0,0,1,1) : new Rect(.43f,0,.57f,1);
        if (view.rect != viewport) view.rect = viewport;
    }

    static Texture2D Wood(int seed)
    {
        const int h = 128, w = 512;
        var texture = new Texture2D(w,h,TextureFormat.RGBA32,true);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 8;
        Color32[] colors = new Color32[w*h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            bool end = x >= 3*h;
            float u = (end ? x-3*h : x) / (float)h, v = y/(float)h;
            float noise = Mathf.PerlinNoise(u*1.7f+seed*11, v*4+2);
            float grain = end ? Vector2.Distance(new Vector2(u,v),new Vector2(-.3f,.2f+seed*.25f))
                              : v + noise*.075f + .018f*Mathf.Sin(u*4+seed);
            float fiber = Mathf.PerlinNoise(u*5+seed,grain*95);
            float ring = Mathf.Pow(.5f+.5f*Mathf.Sin(88*grain+noise*4), 5);
            float tone = .65f + noise*.35f + (fiber-.5f)*.45f - ring*.29f - (end ? .14f : 0f);
            bool edge = y<2 || y>=h-2 || x<2 || x>=w-2 || (x>=3*h-2 && x<3*h+2);
            colors[y*w+x] = edge ? Color.black : Color.Lerp(new Color32(142,70,25,255),
                new Color32(255,207,139,255),tone);
        }
        texture.SetPixels32(colors);
        texture.Apply(true,true);
        return texture;
    }

    void OnGUI()
    {
        if (CameraController.Playing || Event.current.type != EventType.Repaint) return;
        float width = Screen.width*.43f, height = Screen.height;
        float scale = Mathf.Min(width/480f, height/680f);
        float left = (width-380*scale)/2, top = (height-570*scale)/2;
        Color gold = new Color32(248,185,104,255);
        Color paper = new Color32(255,243,218,255);
        Color ink = new Color32(21,44,44,255);
        void Box(Rect r, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        void Label(string text, int y, int size, Color color, bool bold = false)
        {
            var style = new GUIStyle(GUI.skin.label);
            style.font = font;
            style.fontSize = Mathf.Max(1,Mathf.RoundToInt(size*scale));
            style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            style.normal.textColor = color;
            style.padding = new RectOffset();
            GUI.Label(new Rect(left, top+y*scale, width-left, size*2*scale), text, style);
        }
        Box(new Rect(0,0,width+1,height), ink);
        Box(new Rect(left,top,52*scale,5*scale),gold);
        Label("木のタワー",24,24,gold,true);
        Label("TIMBER",56,82,paper,true);
        Label("一本抜いて、上に積もう。",175,24,paper);
        Label("操作方法",260,20,gold,true);
        Label("左ドラッグ　　ブロックを動かす",308,22,paper);
        Label("右ドラッグ　　視点を回す・上下移動",355,21,paper);
        Label("ホイール　　　拡大・縮小",402,22,paper);
        Box(new Rect(left,top+498*scale,380*scale,68*scale),gold);
        Label("　 ENTER   でスタート　 →",514,24,ink,true);
    }

    void OnDestroy()
    {
        foreach (var item in generated) if (item) Destroy(item);
    }
}

