using UnityEngine;
namespace Aterna.Batava
{
    // Painted animated surface and textured depth. No line-based water geometry.
    [ExecuteAlways]
    public sealed class MarshWaterView:MonoBehaviour
    {
        public Vector2 dimensions=new Vector2(6,3);
        public Vector2 offset;
        public bool surge;
        [Range(0,1)]public float fill=1,opacity=1;
        GameObject generated;Mesh mesh,crestMesh;MeshRenderer body;MeshRenderer[] tiles;MarshWaterAssets assets;
        float clock,lastFill=-1,lastOpacity=-1;Vector2 builtSize;MaterialPropertyBlock properties;
        public int FrameIndex{get;private set;}
        public bool HasPaintedAssets=>assets&&assets.surface.Length==8&&body;
        void OnEnable(){Ensure();}
        void Ensure()
        {
            if(generated)return;assets=MarshWaterAssets.Current;if(!assets||!assets.bodyMaterial)return;
            generated=new GameObject("Painted marsh water"){hideFlags=HideFlags.HideAndDontSave};generated.transform.SetParent(transform,false);
            body=generated.AddComponent<MeshRenderer>();body.sharedMaterial=assets.bodyMaterial;body.sortingOrder=11;mesh=new Mesh{name="Marsh water depth mesh"};generated.AddComponent<MeshFilter>().sharedMesh=mesh;
            properties=new MaterialPropertyBlock();builtSize=dimensions;int count=Mathf.Max(1,Mathf.CeilToInt(dimensions.x/3.5f));tiles=new MeshRenderer[count];crestMesh=new Mesh{name="Water crest quad",vertices=new[]{Vector3.zero,Vector3.right,Vector3.up,new Vector3(1,1,0)},uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one},triangles=new[]{0,2,1,1,2,3}};crestMesh.RecalculateBounds();
            for(int i=0;i<count;i++){var go=new GameObject("Animated water crest"){hideFlags=HideFlags.HideAndDontSave};go.transform.SetParent(generated.transform,false);go.AddComponent<MeshFilter>().sharedMesh=crestMesh;tiles[i]=go.AddComponent<MeshRenderer>();tiles[i].sortingOrder=12;if(assets.surfaceMaterial)tiles[i].sharedMaterial=assets.surfaceMaterial;}
        }
        void Update()
        {
            if(generated&&builtSize!=dimensions)Clear();Ensure();if(!generated)return;if(Application.IsPlaying(gameObject))clock+=Time.deltaTime;
            generated.transform.localPosition=offset;bool visible=fill>.002f&&opacity>.002f;body.enabled=visible;
            var frames=surge?assets.surge:assets.surface;FrameIndex=frames.Length>0?(int)(clock*(surge?8:6))%frames.Length:0;
            float w=dimensions.x,h=dimensions.y,top=-h*.5f+h*fill;
            if(mesh.vertexCount==0||lastFill!=fill||lastOpacity!=opacity){lastFill=fill;lastOpacity=opacity;const int rows=6;int columns=Mathf.Max(4,Mathf.CeilToInt(w/1.5f));var vertices=new Vector3[(columns+1)*(rows+1)];var uv=new Vector2[vertices.Length];var colors=new Color[vertices.Length];var indices=new int[columns*rows*6];int index=0;
            for(int y=0;y<=rows;y++)for(int x=0;x<=columns;x++)
            {
                float fx=x/(float)columns,fy=y/(float)rows;int v=y*(columns+1)+x;float wave=y==rows?Mathf.Sin(clock*1.6f+fx*w)*.025f:0;
                vertices[v]=new Vector3((fx-.5f)*w,Mathf.Lerp(-h*.5f,top,fy)+wave,0);uv[v]=new Vector2(fx*w/10,fy);
                float edge=Mathf.Clamp01(Mathf.Min(fx,1-fx)*w/.35f),depth=y==0?0:Mathf.Lerp(.68f,.56f,fy);colors[v]=new Color(1,1,1,depth*edge*opacity);
                if(x<columns&&y<rows){indices[index++]=v;indices[index++]=v+columns+1;indices[index++]=v+1;indices[index++]=v+1;indices[index++]=v+columns+1;indices[index++]=v+columns+2;}
            }
            mesh.Clear();mesh.vertices=vertices;mesh.uv=uv;mesh.colors=colors;mesh.triangles=indices;mesh.RecalculateBounds();}properties.Clear();properties.SetFloat("_Flow",clock*.012f);body.SetPropertyBlock(properties);
            for(int i=0;i<tiles.Length;i++)
            {
                var tile=tiles[i];tile.enabled=visible&&frames.Length>0;if(!tile.enabled)continue;var sprite=frames[(FrameIndex+i)%frames.Length];float width=w/tiles.Length+.3f,height=surge?.95f:.65f;
                var rect=sprite.rect;properties.Clear();properties.SetTexture("_MainTex",sprite.texture);properties.SetVector("_Rect",new Vector4(rect.x/sprite.texture.width,rect.y/sprite.texture.height,rect.width/sprite.texture.width,rect.height/sprite.texture.height));properties.SetColor("_Color",new Color(.87f,.94f,.89f,(surge?.92f:.42f)*opacity));tile.SetPropertyBlock(properties);
                tile.transform.localPosition=new Vector3(-w*.5f+w/tiles.Length*i,top-(surge?.24f:.61f),0);tile.transform.localScale=new Vector3(width,height,1);
            }
        }
        void Clear(){if(crestMesh){if(Application.IsPlaying(gameObject))Destroy(crestMesh);else DestroyImmediate(crestMesh);crestMesh=null;}if(generated){if(Application.IsPlaying(gameObject))Destroy(generated);else DestroyImmediate(generated);}if(mesh){if(Application.IsPlaying(gameObject))Destroy(mesh);else DestroyImmediate(mesh);}generated=null;mesh=null;}
        void OnDisable(){Clear();}
    }
}




