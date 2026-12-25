using UnityEngine;
using UnityEngine.UI;
using static Cay.InkUI;

namespace Cay
{
    public partial class CayGame
    {
        static readonly Color Navy = new Color32(9, 19, 30, 255), Silver = new Color32(183, 202, 213, 255);
        static readonly float[] SceneryWidth = { .49f, .63f, .63f, .64f, .64f };
        static readonly float[] Horizon = { .48f, .45f, .51f, .48f, .55f };
        int campaignArena, contract, unlockedOperation = -1;
        bool contractsOpen, canDrag, scrolling;
        float stride, scroll, scrollStart, targetScroll, maxScroll, entry, cardW, cardH;
        Rect viewport;
        RectTransform strip, reveal, selection;
        ActionZone[] cards;
        RawImage[] ticks;
        float selectedAt;
        int FirstContract(int arena)
        {
            int i = 0;
            while (i < book.missions.Length && CayBook.Arena(i) < arena) i++;
            return i;
        }

        void CloseOperations()
        {
            cards = null; ticks = null; strip = reveal = selection = null;
            canDrag = scrolling = false;
        }

        Text Left(string line, float x, float y, float w, int size, Color color, Transform root = null, bool display = true)
        {
            var t = u.Label(line, x + w/2, y, w, size+10, size, color, display, false, root);
            t.alignment = TextAnchor.MiddleLeft;
            return t;
        }

        // Each painting has a different safe landscape region to the left of the character.
        void Scenery(int arena, RectTransform root, float w, float h)
        {
            var tex = arena == 0 ? book.Pic("BackdropCay") : Resources.Load<Texture2D>("Arenas/Home"+arena);
            float ratio = w*tex.height/(h*tex.width);
            float dx = Mathf.Min(SceneryWidth[arena],ratio), dy = dx/ratio;
            float y = Mathf.Clamp(Horizon[arena]-dy*.5f,0,1-dy);
            var image = u.Box(w/2,h/2,w,h,White,root);
            image.texture = tex;
            image.uvRect = new Rect((SceneryWidth[arena]-dx)*.5f,y,dx,dy);
            u.Node("Vignette",w/2,h*.69f,w,h*.62f,root).gameObject.AddComponent<OperationShade>();
        }

        void Campaign()
        {
            CloseOperations();
            u.Back(true);
            u.Flood(new Color(.016f,.046f,.078f,.79f));
            float top = u.Wide ? 62 : 82;
            u.Box(u.screenCenter.x,top-1,u.extent.x,2,new Color(.38f,.46f,.53f));
            u.Button("<",40,top/2,50,46,Back,1,28);
            string title = contractsOpen ? "SELECT CONTRACT" : "MILITARY OPERATIONS";
            int first = FirstContract(campaignArena), count = FirstContract(campaignArena+1)-first;
            string progress = contractsOpen ? $"{Mathf.Clamp(p.cleared-first,0,count)} / {count}   CONTRACTS CLEARED" :
                $"{p.cleared:00} / {book.missions.Length}   CONTRACTS CLEARED";
            Left(title,80,u.Wide?31:30,u.Wide?W-320:308,u.Wide?31:27,White);
            if (u.Wide) u.Label(progress,W-123,31,218,30,15,Gold,true);
            else Left(progress,81,57,308,14,Gold);
            entry = Time.unscaledTime;
            if (contractsOpen) ContractSheet(top);
            else Operations(top);
            OperationsStep();
        }

        void Operations(float top)
        {
            int count = CayBook.Arenas.Length;
            bool wide = u.Wide;
            viewport = new Rect(12,top+10,W-24,H-top-70);
            cardW = wide ? Mathf.Clamp(W*.406f,276,355) : viewport.width-8;
            cardH = wide ? viewport.height-8 : Mathf.Clamp(viewport.height*.406f,212,269);
            stride = (wide?cardW:cardH)+14;
            float length = wide ? viewport.width : viewport.height;
            maxScroll = Mathf.Max(0,count*stride-6-length);
            var mask = u.Node("Operations",viewport.center.x,viewport.center.y,viewport.width,viewport.height);
            mask.gameObject.AddComponent<RectMask2D>();
            strip = u.Node("Cards",viewport.width/2,viewport.height/2,viewport.width,viewport.height,mask);
            cards = new ActionZone[count];
            ticks = new RawImage[count];
            if (unlockedOperation >= 0 && FirstContract(unlockedOperation)<p.stage) campaignArena = unlockedOperation;
            scroll = targetScroll = CardOffset(campaignArena);
            for(int i=0;i<count;i++)
            {
                int id=i;
                float x=4+cardW/2+(wide?stride*i:0), y=4+cardH/2+(wide?0:stride*i);
                var root=u.Node("Operation "+(i+1),x,y,cardW,cardH,strip);
                ArenaCard(i,root);
                cards[i]=u.Zone(root,default,()=>OpenContracts(id));
                float nav=X+(i-(count-1)/2f)*47;
                var jump=u.Node("Jump "+i,nav,H-30,46,46);
                ticks[i]=u.Box(23,39,31,3,Silver,jump);
                u.Label($"{i+1:00}",23,21,44,27,17,White,true,false,jump);
                u.Zone(jump,new Rect(nav-23,H-53,46,46),()=>FocusOperation(id));
            }
            u.Button("<",X-149,H-30,48,43,()=>ScrollOperations(-1),1,23);
            u.Button(">",X+149,H-30,48,43,()=>ScrollOperations(1),1,23);
            unlockedOperation=-1;
        }

        void ArenaCard(int id, RectTransform root)
        {
            float w=cardW,h=cardH;
            int first=FirstContract(id), total=FirstContract(id+1)-first;
            int done=Mathf.Clamp(p.cleared-first,0,total);
            bool locked=first>=p.stage, complete=done==total, current=id==CayBook.Arena(mission);
            Color highlight=current?Gold:complete?Mint:Silver;
            u.Box(w/2,h/2,w,h,current?Gold:Ink,root);
            u.Art(current?"Plate8":"Plate1",w/2,h/2,w-3,h-3,false,root);
            var frame=u.Node("Landscape",w/2,h/2,w-14,h-14,root);
            Scenery(id,frame,w-14,h-14);
            u.Box(52,28,90,29,Navy,root);
            Left($"OP  /  {id+1:00}",18,28,71,17,Gold,root);
            string state=locked?"LOCKED":complete?"CLEARED":current?"CURRENT":"AVAILABLE";
            u.Box(w-66,28,118,29,current&&!complete?Gold:Navy,root);
            u.Art(locked?"Badge6":complete?"Badge8":current?"Badge2":"Badge7",w-111,28,22,22,true,root);
            u.Label(state,w-57,28,86,22,14,current&&!complete?Ink:complete?Mint:White,true,false,root);
            Left(CayBook.Arenas[id].ToUpperInvariant(),19,h-65,w-36,27,White,root);
            Left($"{done} / {total}  CLEARED",20,h-37,109,14,highlight,root);
            if (locked) u.Label($"CLEAR #{first:00} TO UNLOCK",w-93,h-37,150,20,13,White,true,false,root);
            else u.Label(current&&complete?"REPLAY  >":"CONTRACTS  >",w-82,h-37,126,22,15,highlight,true,false,root);
            float step=(w-36)/total;
            for(int j=0;j<total;j++) u.Box(18+(j+.5f)*step,h-18,step-4,4,j<done?Mint:new Color(.31f,.38f,.46f),root);
            if(id!=unlockedOperation || locked) return;
            reveal=u.Node("Unlocked",w/2,h*.43f,w,92,root);
            u.Art("Burst6",w/2,43,w-12,85,false,reveal);
            u.Art("Plate3",w/2,46,212,49,false,reveal);
            u.Art("Badge7",w/2-79,45,33,34,true,reveal);
            u.Label("UNLOCKED",w/2+16,45,143,36,25,Ink,true,false,reveal);
        }

        float CardOffset(int i)
        {
            float margin = ((u.Wide ? viewport.width : viewport.height) - stride + 6) * .5f;
            return Mathf.Clamp(stride*i-margin,0,maxScroll);
        }
        void FocusOperation(int id)
        {
            campaignArena=Mathf.Clamp(id,0,cards.Length-1);
            targetScroll=CardOffset(campaignArena);
        }
        void ScrollOperations(float direction) => FocusOperation(campaignArena+(int)direction);

        void OpenContracts(int id)
        {
            FocusOperation(id);
            int first=FirstContract(id);
            if (first>=p.stage) return;
            contract=CayBook.Arena(mission)==id?mission:Mathf.Min(FirstContract(id+1),p.stage)-1;
            contractsOpen=true;
            Draw();
        }

        void BeginScroll(Vector2 at)
        {
            canDrag=viewport.Contains(at);
            scrolling=false;
            scrollStart=scroll;
        }

        bool DragOperations(Vector2 at)
        {
            if(!canDrag) return false;
            float delta=u.Wide?start.x-at.x:start.y-at.y;
            if(!scrolling && Mathf.Abs(delta)<7) return false;
            if(held!=null) { held.down=false; held=null; }
            scrolling=true;
            scroll=targetScroll=Mathf.Clamp(scrollStart+delta,0,maxScroll);
            return true;
        }

        void EndScroll()
        {
            if(scrolling)
            {
                float delta=u.Wide?start.x-last.x:start.y-last.y;
                int id=Mathf.RoundToInt((scroll-maxScroll*.5f)/stride+(cards.Length-1)*.5f);
                if (Mathf.Abs(delta) > 24 && id == campaignArena) id += (int)Mathf.Sign(delta);
                if(Time.unscaledTime-downTime<.35f && Mathf.Abs(delta)>24)
                    id=campaignArena+(int)Mathf.Sign(delta);
                if(scroll<=.01f) id=0;
                else if(scroll>=maxScroll-.01f) id=cards.Length-1;
                FocusOperation(id);
            }
            scrolling=canDrag=false;
        }
        void OperationsStep()
        {
            if(!strip) return;
            float t=Time.unscaledTime-entry;
            float ease=Mathf.SmoothStep(0,1,t/.23f);
            if(contractsOpen)
            {
                strip.anchoredPosition=new Vector2(X+(1-ease)*38,-Y);
                strip.localScale=Vector3.one*(.965f+.035f*ease);
                if(selection) selection.localScale=Vector3.one*(1+.026f*Mathf.Sin(Mathf.Clamp01((Time.unscaledTime-selectedAt)*5)*Mathf.PI));
                return;
            }
            if(pointer<0) scrolling=canDrag=false;
            if(!canDrag) scroll=Mathf.Lerp(scroll,targetScroll,1-Mathf.Exp(-16*Time.unscaledDeltaTime));
            var origin=viewport.size*.5f;
            var shift=(u.Wide?Vector2.right:Vector2.up)*((1-ease)*20-scroll);
            strip.anchoredPosition=new Vector2(origin.x+shift.x,-origin.y-shift.y);
            for(int i=0;i<cards.Length;i++)
            {
                var pos=cards[i].rect.anchoredPosition;
                var center=viewport.position+shift+new Vector2(pos.x,-pos.y);
                var min=Vector2.Max(viewport.min,center-new Vector2(cardW,cardH)*.5f);
                var max=Vector2.Min(viewport.max,center+new Vector2(cardW,cardH)*.5f);
                cards[i].bounds=new Rect(min,Vector2.Max(Vector2.zero,max-min));
                ticks[i].color=i==campaignArena?Gold:new Color(.29f,.38f,.45f);
            }
            if(reveal)
            {
                float pop=Mathf.Clamp01((t-.1f)*4);
                float fade=1-Mathf.SmoothStep(0,1,(t-1.32f)*4);
                reveal.localScale=Vector3.one*(fade*(pop+.22f*Mathf.Sin(pop*Mathf.PI)));
                if(fade<=0) { reveal.gameObject.SetActive(false); reveal=null; }
            }
        }

        void ContractSheet(float top)
        {
            int first=FirstContract(campaignArena), count=FirstContract(campaignArena+1)-first;
            bool wide=u.Wide;
            strip=u.Node("Briefing",X,Y,W,H);
            float side=wide?Mathf.Min(W*.44f,430):W;
            float width=side-32;
            float imageH=wide?H-top-104:Mathf.Min(H-top-94-count*62, count==2?316:228);
            float rowX=wide?(W+side)*.5f:X;
            float rowW=wide?W-side-26:W-32;
            float rowTop=wide?top+10:top+imageH+25;
            float step=Mathf.Min(count==2?91:70,(H-rowTop-(wide?9:82))/count);
            float playY=H-43;
            u.Box(side/2,top+12+imageH/2,width,imageH,Ink,strip);
            u.Art("Plate8",side/2,top+12+imageH/2,width,imageH,false,strip);
            var picture=u.Node("Operation art",side/2,top+12+imageH/2,width-12,imageH-12,strip);
            Scenery(campaignArena,picture,width-12,imageH-12);
            Left($"OPERATION  {campaignArena+1:00}",15,imageH-70,width-42,14,Gold,picture);
            Left(CayBook.Arenas[campaignArena].ToUpperInvariant(),14,imageH-44,width-42,26,White,picture);
            if(count==2)
            {
                rowTop+=wide?25:18;
                Left("CONTRACTS",rowX-rowW/2,rowTop-15,rowW,15,Silver,strip);
            }
            for(int j=0;j<count;j++)
            {
                int id=first+j;
                var level=book.missions[id];
                bool locked=id>=p.stage, selected=id==contract, done=id<p.cleared;
                float h=step-5,y=rowTop+(j+.5f)*step;
                var row=u.Node("Contract "+(id+1),rowX,y,rowW,h,strip);
                u.Box(rowW/2,h/2,rowW,h,selected?Gold:new Color(.24f,.31f,.37f),row);
                u.Box(rowW/2,h/2,rowW-4,h-4,selected?new Color(.19f,.18f,.13f):Navy,row);
                if(selected) { selection=row; u.Box(4,h/2,6,h,Gold,row); }
                u.Art(locked?"Badge6":done?"Badge8":"Badge2",26,h/2,27,29,true,row);
                Left($"{id+1:00}   {level.title.ToUpperInvariant()}",48,h/2-10,rowW-125,19,selected?Gold:locked?Silver:White,row);
                string difficulty=level.damage<30?"EASY":level.damage<35?"NORMAL":level.damage<38?"HARD":"ELITE";
                string state=locked?"LOCKED":done?"CLEARED":"AVAILABLE";
                Left(difficulty+"   /   "+state,49,h/2+11,rowW-122,13,done?Mint:Silver,row);
                u.Label("$"+level.reward,rowW-43,h/2,72,28,18,Gold,true,false,row);
                if(!locked) u.Zone(row,new Rect(rowX-rowW/2,y-h/2,rowW,h),()=>SelectContract(id));
            }
            if(wide && count==2)
            {
                var opponent=book.missions[contract];
                float y=rowTop+step*2+31;
                u.Box(rowX,y-19,rowW-8,1,new Color(.43f,.53f,.62f),strip);
                Left("TARGET",rowX-rowW/2+5,y,78,15,Gold,strip);
                Left(book.names[opponent.rival].ToUpperInvariant()+"   /   "+opponent.health+" HP",rowX-rowW/2+90,y,rowW-92,18,White,strip);
            }
            var play=u.Button(contract<p.cleared?"REPLAY":"PLAY",
                side/2,playY,width,63,()=>{ SelectMission(contract); StartBattle(); },3,28,"Icon0");
            play.transform.parent.name="Deploy";
        }

        void SelectMission(int id)
        {
            mission=id;
            p.selectedContract=id+1;
            p.Save();
        }

        void SelectContract(int id)
        {
            contract=id;
            SelectMission(id);
            selectedAt=Time.unscaledTime;
            Draw();
            entry-=1;
            OperationsStep();
        }
    }

    // One translucent quad per painting protects text contrast over bright scenery.
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class OperationShade : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            Color32 dark=new Color32(4,13,22,252), clear=new Color32(4,13,22,0);
            // Keep the title legible over the breaking surf and the desert sky.
            float band = r.yMin + r.height * .48f;
            Color32 middle = new Color32(4,13,22,183);
            vh.AddVert(new Vector3(r.xMin,r.yMin),dark,Vector2.zero);
            vh.AddVert(new Vector3(r.xMin,band),middle,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,band),middle,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,r.yMin),dark,Vector2.zero);
            vh.AddVert(new Vector3(r.xMin,r.yMax),clear,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,r.yMax),clear,Vector2.zero);
            vh.AddTriangle(0,1,2); vh.AddTriangle(2,3,0);
            vh.AddTriangle(1,4,5); vh.AddTriangle(5,2,1);
        }
    }
}
