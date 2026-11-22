using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace TiemVaCharacters
{
    // A weighted 2D portrait mesh. Feet remain planted while torso, head and prop move.
    [AddComponentMenu("Tiem Va/Character Puppet")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CharacterPuppet : MaskableGraphic, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public enum Role { Seamstress, Grandma, Merchant }
        public Role role;
        public Texture2D portrait;
        public Material portraitMaterial;
        [Range(0,1.5f)] public float intensity=1;
        public bool paused;
        public UnityEvent onClicked=new UnityEvent();
        public UnityEvent onReactionFinished=new UnityEvent();
        public float Duration {get{return role==Role.Grandma?1.5f:role==Role.Merchant?1.4f:1.35f;}}
        public bool IsReacting {get{return reacting;}}
        public override Texture mainTexture {get{return portrait?portrait:Texture2D.whiteTexture;}}
        Material owned;
        float time, reactionTime, head, headVelocity, arm, armVelocity, body, nod, book, hover;
        float nextBlink, blinkStart=-10, blinkLeft, blinkRight;
        bool reacting, hovered;
        protected override void OnEnable()
        {
            base.OnEnable();
            if(portraitMaterial){owned=new Material(portraitMaterial);material=owned;}
            time=(int)role*.79f; nextBlink=time+2.1f+(int)role*.67f;
            ConfigureEyes();
        }
        protected override void OnDisable()
        {
            base.OnDisable();if(owned){if(Application.isPlaying)Destroy(owned);else DestroyImmediate(owned);}
            owned=null;material=null;reacting=false;head=arm=headVelocity=armVelocity=0;hover=0;hovered=false;
        }
        void ConfigureEyes()
        {
            if(!owned)return;
            if(role==Role.Seamstress)
            {
                owned.SetVector("_EyeL",new Vector4(.414f,.831f,.041f,.013f));
                owned.SetVector("_EyeR",new Vector4(.555f,.860f,.058f,.014f));
                owned.SetFloat("_EyeTilt",.35f);
            }
            else if(role==Role.Merchant)
            {
                owned.SetVector("_EyeL",new Vector4(.450f,.889f,.026f,.009f));
                owned.SetVector("_EyeR",new Vector4(.554f,.890f,.037f,.010f));
                owned.SetFloat("_EyeTilt",.03f);
            }
            else{owned.SetVector("_EyeL",Vector4.zero);owned.SetVector("_EyeR",Vector4.zero);}
        }
        static float Ease(float a,float b,float t){return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));}
        static float Pulse(float a,float b,float c,float d,float t){return Ease(a,b,t)*(1-Ease(c,d,t));}
        void Update()
        {
            if(!Application.isPlaying||paused)return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);time+=dt;
            float breath=Mathf.Sin(time*1.65f+(int)role);
            float headTarget=Mathf.Sin(time*.8f)*.55f+Mathf.Sin(time*.37f+1)*.22f;
            float armTarget=Mathf.Sin(time*1.1f+.8f)*.3f;
            body=breath*.0018f;nod=0;book=0;
            blinkLeft=blinkRight=0;
            if(time>=nextBlink){blinkStart=time;nextBlink=time+3.3f+Mathf.Sin(time*1.71f)*.9f;}
            float bt=time-blinkStart;
            if(bt>=0&&bt<.18f)blinkLeft=blinkRight=Mathf.Sin(bt/.18f*Mathf.PI);
            if(reacting)
            {
                reactionTime+=dt;float t=reactionTime/Duration*(role==Role.Grandma?2.7f:role==Role.Merchant?2.5f:2.3f);
                if(role==Role.Seamstress)
                {
                    headTarget+=-2*Pulse(0,.16f,.20f,.36f,t)+6*Pulse(.20f,.48f,1.15f,1.85f,t);
                    armTarget+=-7*Pulse(.28f,.65f,1.12f,1.90f,t);
                    nod=2.5f*Pulse(.22f,.55f,1.1f,1.8f,t);
                    body+=.006f*Pulse(.2f,.6f,1.1f,1.8f,t);
                    blinkRight=Mathf.Max(blinkRight,Pulse(.56f,.63f,.81f,.94f,t));
                }
                else if(role==Role.Grandma)
                {
                    book=Pulse(.14f,.65f,1.7f,2.4f,t);
                    headTarget+=-3*Pulse(.35f,.65f,.9f,1.20f,t)+2*Pulse(1.15f,1.42f,1.6f,2.05f,t);
                    nod=-4*Pulse(.4f,.7f,.82f,1.1f,t)-3*Pulse(1.2f,1.48f,1.58f,1.9f,t);
                    body+=Mathf.Sin(t*9)*.002f*Pulse(.6f,.8f,1.6f,2.1f,t);
                    armTarget+=1.5f*book;
                }
                else
                {
                    headTarget+=-3.5f*Pulse(.2f,.5f,.85f,1.3f,t)+2*Pulse(.85f,1.25f,1.6f,2.15f,t);
                    armTarget+=-9*Pulse(.15f,.65f,1.3f,2.1f,t);
                    nod=-3*Pulse(.25f,.5f,.75f,1.2f,t);
                    body+=.007f*Pulse(.15f,.7f,1.1f,2f,t);
                }
                if(reactionTime>=Duration){reacting=false;head=arm=headVelocity=armVelocity=0;nod=book=0;onReactionFinished.Invoke();}
            }
            head=Mathf.SmoothDamp(head,headTarget,ref headVelocity,.105f,100,dt);
            arm=Mathf.SmoothDamp(arm,armTarget,ref armVelocity,.16f,100,dt);
            hover=Mathf.MoveTowards(hover,hovered?1:0,dt*5);
            if(owned){owned.SetVector("_Blink",new Vector4(blinkLeft,blinkRight,0,0));}
            SetVerticesDirty();
        }
        public void React()
        {
            if(reacting||paused)return;reactionTime=0;reacting=true;onClicked.Invoke();
        }
        public void OnPointerClick(PointerEventData data){if(data.button==PointerEventData.InputButton.Left)React();}
        public void OnPointerEnter(PointerEventData data){hovered=true;}
        public void OnPointerExit(PointerEventData data){hovered=false;}
        static Vector2 Rotate(Vector2 p,Vector2 pivot,float degrees)
        {
            float a=degrees*Mathf.Deg2Rad,s=Mathf.Sin(a),c=Mathf.Cos(a);p-=pivot;
            return pivot+new Vector2(c*p.x-s*p.y,s*p.x+c*p.y);
        }
        Vector2 Deform(Vector2 uv,Vector2 size)
        {
            Vector2 p=Vector2.Scale(uv,size);float h=size.y;
            float torso=Ease(.17f,.48f,uv.y);
            p.y+=h*body*torso*intensity;
            p.x+=(uv.x-.5f)*size.x*body*torso*.45f*intensity;
            Vector2 neck;float hw,aw=0;
            if(role==Role.Seamstress)
            {
                neck=new Vector2(.52f,.735f);hw=Ease(.70f,.78f,uv.y);
                aw=(1-Ease(.40f,.54f,uv.x))*Ease(.40f,.48f,uv.y)*(1-Ease(.65f,.73f,uv.y));
                p=Vector2.Lerp(p,Rotate(p,Vector2.Scale(new Vector2(.32f,.69f),size),arm*intensity),aw);
            }
            else if(role==Role.Grandma)
            {
                neck=new Vector2(.55f,.61f);hw=Ease(.59f,.66f,uv.y);
                float dx=(uv.x-.60f)/.40f,dy=(uv.y-.48f)/.20f;
                aw=Mathf.Clamp01(1-(dx*dx+dy*dy));
                p.y+=h*.012f*book*aw*intensity;
                p.x+=(.60f-uv.x)*size.x*.015f*book*aw*intensity;
            }
            else
            {
                neck=new Vector2(.51f,.72f);hw=Ease(.69f,.78f,uv.y)*Ease(.27f,.36f,uv.x);
                aw=(1-Ease(.25f,.37f,uv.x))*Ease(.51f,.62f,uv.y);
                p=Vector2.Lerp(p,Rotate(p,Vector2.Scale(new Vector2(.31f,.62f),size),arm*intensity),aw);
            }
            float hairLag=Mathf.Sin(time*1.7f-.4f)*.45f*Ease(.86f,.98f,uv.y);
            p=Vector2.Lerp(p,Rotate(p,Vector2.Scale(neck,size),(head+hairLag)*intensity),hw);
            p.y+=nod*hw*intensity;
            float lean=Mathf.Sin(time*.66f)*.18f*intensity;
            p=Rotate(p,new Vector2(size.x*.5f,0),lean);
            p.x=size.x*.5f+(p.x-size.x*.5f)*(1+hover*.012f);
            p.y*=1+hover*.006f;
            return p;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!portrait)return;
            Rect r=GetPixelAdjustedRect();Vector2 size=r.size;
            const int columns=36,rows=72;
            for(int y=0;y<=rows;y++)for(int x=0;x<=columns;x++)
            {
                Vector2 uv=new Vector2(x/(float)columns,y/(float)rows);
                Vector2 p=Deform(uv,size)+r.min;
                vh.AddVert(new Vector3(p.x,p.y,0),color,uv);
            }
            for(int y=0;y<rows;y++)for(int x=0;x<columns;x++)
            {
                int a=y*(columns+1)+x,b=a+columns+1;
                vh.AddTriangle(a,b,a+1);vh.AddTriangle(a+1,b,b+1);
            }
        }
    }
}
