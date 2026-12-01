using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Transparent seal light. The harbor still owns every pixel of the sky.
    public sealed class MailRevealSky : RawImage
    {
        static readonly int Dye=Shader.PropertyToID("_Dye"), Pose=Shader.PropertyToID("_Pose"), View=Shader.PropertyToID("_View");
        Material ink;

        internal void Prepare()
        {
            raycastTarget=false;
            ink=new Material(Resources.Load<Shader>("Watermill/Atelier/MailUnseal"));
            material=ink;
            canvasRenderer.SetAlpha(0);
        }

        internal void Paint(Color grade,float charge,float secondsSinceBreak,float strength,float clock)
        {
            var bounds=rectTransform.rect;
            if(bounds.width<=0 || bounds.height<=0)return;
            ink.SetVector(View,new Vector4(bounds.height/bounds.width,.5f+57/bounds.height,0,0));
            ink.SetVector(Dye,new Vector4(grade.r,grade.g,grade.b,1));
            ink.SetVector(Pose,new Vector4(charge,secondsSinceBreak,strength,clock));
            canvasRenderer.SetAlpha(1);
        }

        protected override void OnDestroy()
        {
            if(ink)Destroy(ink);
            base.OnDestroy();
        }
    }
}
