using System.IO;
using UnityEditor;
using UnityEngine;

// Small vector-drawn inventory glyphs; baked once into reusable transparent assets.
public static class CampaignIconFactory
{
    const string Dir="Assets/Art/UI/CampaignIcons/";
    public static Sprite Get(string id)
    {
        Directory.CreateDirectory(Dir);string path=Dir+id+".png";
        var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing)return existing;
        if(!File.Exists(path))
        {
            var t=new Texture2D(128,128,TextureFormat.RGBA32,false);var p=new Color[128*128];
            void Line(float ax,float ay,float bx,float by,float width=2.3f)
            {
                var a=new Vector2(ax,ay);var b=new Vector2(bx,by);var ab=b-a;
                for(int y=0;y<128;y++)for(int x=0;x<128;x++){var v=new Vector2(x,y);float f=Mathf.Clamp01(Vector2.Dot(v-a,ab)/Mathf.Max(.01f,ab.sqrMagnitude));float alpha=Mathf.Clamp01(width+.7f-Vector2.Distance(v,a+ab*f));if(alpha>p[y*128+x].a)p[y*128+x]=new Color(.88f,.73f,.43f,alpha);}
            }
            void Ring(float x,float y,float radius){for(int i=0;i<40;i++){float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20;Line(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius,x+Mathf.Cos(b)*radius,y+Mathf.Sin(b)*radius,1.8f);}}
            if(id=="sword"||id=="copperspear")
            {float tip=id=="sword"?101:112;Line(38,20,88,tip);Line(88,tip,70,tip-17);Line(88,tip,91,tip-26);Line(46,39,67,27);if(id=="sword"){Line(58,52,88,tip);Line(64,48,88,tip);Line(35,19,45,15);}else{Line(43,28,52,21);Line(74,90,88,tip);}}
            else if(id=="hook"){Line(37,17,55,58);Line(55,58,83,72);Line(83,72,96,99);Line(96,99,73,89);Line(73,89,68,69);Line(55,58,34,82);Line(34,82,32,100);Line(32,100,49,91);}
            else if(id=="dive")
            {for(int i=0;i<3;i++){int y=26+i*25;Line(18,y,34,y+5);Line(34,y+5,50,y);Line(78,y,94,y+5);Line(94,y+5,110,y);}Line(64,106,64,31);Line(49,47,64,31);Line(79,47,64,31);}
            else if(id=="tideanchor"||id=="tidememory")
            {Ring(64,75,28);Line(64,47,64,18);Line(47,25,64,18);Line(81,25,64,18);if(id=="tidememory"){Ring(64,75,14);Line(58,104,64,116);Line(64,116,70,104);}}
            else if(id=="restore"||id=="livingmoss")
            {Ring(64,64,37);Line(64,39,64,89,5);Line(39,64,89,64,5);}
            else if(id=="cleave")
            {Line(36,19,84,100);Line(24,46,56,29);for(int i=0;i<18;i++){float a=(i*5+5)*Mathf.Deg2Rad,b=(i*5+10)*Mathf.Deg2Rad;Line(40+Mathf.Cos(a)*65,32+Mathf.Sin(a)*65,40+Mathf.Cos(b)*65,32+Mathf.Sin(b)*65);}}
            else
            {Line(64,20,64,94);Line(64,54,35,83);Line(35,83,28,100);Line(28,100,50,92);Line(50,92,64,72);Line(64,68,90,89);Line(90,89,105,91);Line(105,91,95,73);Line(95,73,64,57);Line(48,18,80,18);}
            t.SetPixels(p);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);
        }
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.spritePixelsPerUnit=100;imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
