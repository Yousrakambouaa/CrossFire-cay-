using UnityEngine;
using UnityEngine.UI;
using static Cay.InkUI;

namespace Cay
{
    public partial class CayGame
    {
        static readonly string[] Roles = { "POINT OPERATIVE", "RIFLEMAN", "HEAVY", "ELITE SNIPER" };
        RectTransform activePortrait, crewInfo, crewAction;
        float deployedAt = -1, crewEntered;
        bool returnAfterDeploy;

        void Crew()
        {
            crewEntered = Time.unscaledTime;
            if (deployedAt < 0) returnAfterDeploy = false;
            bool wide = u.Wide;
            float width = wide ? Mathf.Min(393, W*.50f) : 370;
            float x = wide ? W-width/2-20 : X;
            float actionY = wide ? H-42 : H-46;
            float cardWidth = (width-27)/4;
            float cardHeight = cardWidth+17;
            float cardsY = actionY-46-cardHeight/2;
            float infoY = wide ? (cardsY-cardHeight/2+56)/2 : cardsY-cardHeight/2-47;
            float modelX = wide ? (x-width/2)/2 : X;
            float modelH = wide ? Mathf.Min(H-44,2*modelX*1.12f) : Mathf.Min(infoY-77,W*1.22f);
            float modelW = Mathf.Min(wide ? 2*modelX+18 : W,modelH*1.03f);
            float modelY = wide ? H-modelH/2 : infoY-30-modelH/2;
            float feet=modelY+modelH*.45f;

            // Fill the safe area while keeping the workshop window visible in portrait.
            var art=book.Pic("BackdropShop");
            float top=u.screenCenter.y-u.extent.y/2;
            float h=wide?u.extent.y:(feet-top)/.94f;
            float w=Mathf.Max(u.extent.x,h*art.width/art.height);
            float artX=u.screenCenter.x+(wide?0:(w-u.extent.x)*.255f);
            u.Art("BackdropShop",artX,top+h/2,w,h,false);
            if (!wide)
            {
                // Extend the foreground floorboards behind the roster, keeping the
                // original perspective and horizon behind the standing model.
                float bottom=u.screenCenter.y+u.extent.y/2;
                float split=top+h;
                var floor=u.Art("BackdropShop",artX,(bottom+split)/2,w,bottom-split+1,false);
                floor.uvRect=new Rect(0,.08f,1,-.08f);
            }
            u.Flood(new Color(.08f,.045f,.04f,.16f));
            void Shade(float cx,float cy,float sw,float sh,float rotation)
            {
                var rt=u.Node("Workshop shade",cx,cy,sw,sh);
                rt.localEulerAngles=Vector3.forward*rotation;
                rt.gameObject.AddComponent<OperationShade>();
            }
            Shade(u.screenCenter.x,45,u.extent.x,154,180);
            if(wide) Shade(W-112,Y,u.extent.y,W*.97f,90);
            else Shade(u.screenCenter.x,H-135,u.extent.x,420,0);
            var shadow=u.Node("Contact shadow",modelX-modelH*(wide?.10f:.105f),feet,modelH*.56f,modelH*.09f);
            shadow.gameObject.AddComponent<CrewShadow>();
            preview=new Inspection(book,p,u,agent,modelY,true,modelX,modelW,modelH,true);

            u.Art("Badge1",32,30,34,36);
            Left("CREW",55,30,123,29,White);
            u.Art("Gear6",W-176,30,38,30);
            Left("$"+p.cash,W-152,30,88,20,Mint);
            u.Button("",W-36,31,49,44,Back,1,17,"Icon8");

            crewInfo=u.Node("Operative",x,infoY,width,wide?123:85);
            float mid=crewInfo.sizeDelta.y/2;
            float nameY=wide?mid-22:mid-11;
            var name=Left(book.names[agent].ToUpperInvariant(),2,nameY,width-108,wide?49:38,Gold,crewInfo);
            name.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(2,-2);
            Left(Roles[agent],4,nameY+(wide?38:28),width-110,16,White,crewInfo);
            u.Box(width-104,nameY+9,2,39,new Color(1,1,1,.42f),crewInfo);
            u.Label(book.hp[agent]+" HP",width-49,nameY+(wide?9:6),96,39,23,Mint,true,true,crewInfo);
            if (wide)
            {
                u.Box(width/2,mid+35,width-8,1,new Color(1,1,1,.34f),crewInfo);
                Left("RIFLE",4,mid+51,65,14,Silver,crewInfo);
                Left(book.items[p.rifle].title.ToUpperInvariant(),70,mid+51,width-78,16,White,crewInfo);
            }
            else
            {
                u.Label(book.items[p.rifle].title.ToUpperInvariant(),width-49,nameY+32,102,20,14,White,true,true,crewInfo);
            }
            for(int id=0;id<book.cast.Length;id++)
                Portrait(id,x+(id-1.5f)*(cardWidth+9),cardsY,cardWidth,cardHeight);

            bool deployed=agent==p.actor;
            bool owned=(p.roster & (1<<agent))!=0;
            int price=book.prices[agent];
            bool shortFunds=!owned && p.cash<price;
            string label=deployed?"DEPLOYED":owned?"DEPLOY":shortFunds?"NEED $"+(price-p.cash)+" MORE":"RECRUIT    $"+price;
            var plate=u.Button(label,x,actionY,width,wide?58:63,deployed||shortFunds?null:Deploy,
                deployed?2:shortFunds?1:3,shortFunds?20:25,deployed?"Badge8":owned?"Badge5":"Gear6");
            crewAction=(RectTransform)plate.transform.parent;
            if (deployed || shortFunds) plate.color=White;
            CrewStep();
        }

        void Portrait(int id,float x,float y,float w,float h)
        {
            bool selected=agent==id, deployed=p.actor==id;
            var card=u.Node("Portrait "+id,x,y,w,h);
            var tint=selected?Gold:deployed?Mint:new Color(.43f,.48f,.5f);
            u.Box(w/2,h/2+3,w,h,new Color(0,0,0,.55f),card);
            u.Box(w/2,h/2,w,h,tint,card);
            u.Art(selected?"Plate3":"Plate1",w/2,h/2,w-3,h-3,false,card);
            var portrait=u.Box(w/2,w/2,w-5,w-5,White,card);
            portrait.texture=Resources.Load<Texture2D>("Operative"+id);
            u.Box(w/2,h-13,w-4,22,selected?Gold:new Color(.025f,.04f,.055f,.94f),card);
            u.Label(book.names[id].ToUpperInvariant(),w/2,h-13,w-6,22,15,selected?Ink:White,true,false,card);
            if(deployed || (p.roster & (1<<id))==0)
                u.Art(deployed?"Badge8":"Badge6",13,14,20,20,true,card);
            if (selected) activePortrait=card;
            u.Zone(card,new Rect(x-w/2,y-h/2,w,h),()=>
            {
                if (deployedAt>=0 && returnAfterDeploy) return;
                if(agent==id) return;
                deployedAt=-1;
                agent=id;
                Draw();
            });
        }

        void Deploy()
        {
            if ((p.roster & (1<<agent))==0)
            {
                if (p.cash>=book.prices[agent]) { offer=agent+6; Go(Page.Confirm); }
                return;
            }
            p.actor=agent;
            p.Save();
            fx.Tap(true);
            deployedAt=Time.unscaledTime;
            returnAfterDeploy=true;
            Draw();
        }

        void CrewStep()
        {
            float t=Mathf.Clamp01((Time.unscaledTime-crewEntered)*4.5f);
            float pulse=Mathf.Sin(t*Mathf.PI);
            activePortrait.localScale=Vector3.one*(1.035f+.04f*pulse);
            crewInfo.localScale=Vector3.one*Mathf.Lerp(.94f,1,Mathf.SmoothStep(0,1,t));
            if(deployedAt<0) return;
            float elapsed=Time.unscaledTime-deployedAt;
            crewAction.localScale=Vector3.one*(1+.045f*Mathf.Sin(Mathf.Clamp01(elapsed*3)*Mathf.PI));
            if (returnAfterDeploy && elapsed>.48f) Home();
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    sealed class CrewShadow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 r=rectTransform.rect.size*.5f;
            vh.AddVert(Vector3.zero,new Color32(14,6,2,212),Vector2.zero);
            for(int i=0;i<=24;i++)
            {
                float a=i*Mathf.PI/12;
                vh.AddVert(new Vector3(r.x*Mathf.Cos(a),r.y*Mathf.Sin(a)),new Color32(14,6,2,0),Vector2.zero);
                if(i>0) vh.AddTriangle(0,i+1,i);
            }
        }
    }
}
