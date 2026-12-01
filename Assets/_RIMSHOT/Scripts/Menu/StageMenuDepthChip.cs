using System.Collections.Generic;
using UnityEngine;
namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        // One shared opaque mesh: no extra renderer, light or transparent glow per tile.
        private Mesh depthChipMesh;
        private static Mesh BuildDepthChipMesh()
        {
            var vertices=new List<Vector3>();var colors=new List<Color>();var indices=new List<int>();
            void Triangle(Vector3 a,Vector3 b,Vector3 c,Color tint){int start=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);colors.Add(tint);colors.Add(tint);colors.Add(tint);indices.Add(start);indices.Add(start+1);indices.Add(start+2);}
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){Triangle(a,b,c,tint);Triangle(a,c,d,tint);}
            Vector2[] outline={new(-.475f,-.5f),new(-.5f,-.43f),new(-.5f,.43f),new(-.475f,.5f),new(.475f,.5f),new(.5f,.43f),new(.5f,-.43f),new(.475f,-.5f)};
            for(int i=0;i<outline.Length;i++){
                var a=outline[i];var b=outline[(i+1)%outline.Length];
                var outerA=new Vector3(a.x,a.y,-.5f);var outerB=new Vector3(b.x,b.y,-.5f);
                var innerA=new Vector3(a.x*.93f,a.y*.82f,-.53f);var innerB=new Vector3(b.x*.93f,b.y*.82f,-.53f);
                Quad(outerA,outerB,innerB,innerA,new Color(.20f,.25f,.31f));
                Quad(new Vector3(a.x,a.y,.5f),new Vector3(b.x,b.y,.5f),outerB,outerA,new Color(.32f,.38f,.44f));
                Triangle(new Vector3(0,0,-.53f),innerA,innerB,a.y+b.y>0?new Color(1.05f,1.05f,1.05f):new Color(.92f,.92f,.92f));
                Triangle(Vector3.forward*.5f,new Vector3(b.x,b.y,.5f),new Vector3(a.x,a.y,.5f),new Color(.12f,.16f,.2f));
            }
            void Stripe(float x0,float x1,float y0,float y1,Color tint)=>Quad(new Vector3(x0,y0,-.54f),new Vector3(x0,y1,-.54f),new Vector3(x1,y1,-.54f),new Vector3(x1,y0,-.54f),tint);
            Stripe(-.43f,.43f,.30f,.36f,new Color(1.35f,1.35f,1.35f));
            Stripe(-.43f,.43f,-.36f,-.31f,new Color(.58f,.65f,.72f));
            var mesh=new Mesh{name="Arcade Rhythm Panel"};mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
