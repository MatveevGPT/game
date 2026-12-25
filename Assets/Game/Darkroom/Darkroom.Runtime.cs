using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;



public abstract partial class DarkroomRuntime : MonoBehaviour {
    CharacterController body;
    Camera eye,still;
    Material tape;
    RenderTexture live;
    readonly List<RenderTexture> prints=new();
    int phase,index;
    float yaw=14,pitch=5,rip,bob,elapsed;
    bool paused,effects=true,printing,inspect,torch,testing,hidden;
    readonly string[] tasks={"Перевернуть табличку на входе","Забрать конверт с красной лентой на стойке","Включить рубильник слева в проявочной","Напечатать снимок в проявочной","Осмотреть стеллаж под вывеской ФОТО","Открыть дверь 04","Подойти к фигуре в конце коридора","Смена окончена"};
    readonly string[] actions={"Перевернуть табличку","Взять конверт № 04","Включить красный свет","Запустить печать","Отодвинуть стеллаж","Открыть дверь"};
    readonly string[] notes={"Странно. Это наш зал.","За стойкой нет двери.","Он смотрит прямо в объектив."};
    Camera Lens(string name,int w,int h){
        var cam=new GameObject(name).AddComponent<Camera>();
        cam.cullingMask=1;cam.nearClipPlane=.035f;cam.farClipPlane=32;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
        cam.fieldOfView=64;cam.allowHDR=false;cam.allowMSAA=false;
        if(w>0)cam.targetTexture=new RenderTexture(w,h,24);
        return cam;
    }
    void CreateInterior(){
        font=Resources.Load<Font>(night+"russoone");
        if(!font)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        letters=new Material(Resources.Load<Shader>("Letter"));
        LoadBake();
        BuildRoom();
    }
#if UNITY_EDITOR
    // Called only on a disposable instance owned by the preview scene.
    public void BuildEditorInterior(){
        CreateInterior();
        letters.mainTexture=font.material.mainTexture;
        strip.sharedMaterial=Finish(red,8);
        foreach(var mat in materials.Values){
            mat.SetFloat("_LabPower",1);
            mat.SetFloat("_Fault",0);
            mat.SetVector("_Beam",Vector4.zero);
        }
    }
    public void PreviewEye(Vector3 position){
        letters.mainTexture=font.material.mainTexture;
        foreach(var mat in materials.Values)mat.SetVector("_Eye",position);
    }
    public void ReleaseEditorInterior(){
        foreach(var mat in materials.Values)if(mat)DestroyImmediate(mat);
        foreach(var mesh in customMeshes)if(mesh)DestroyImmediate(mesh);
        if(baked)DestroyImmediate(baked);
        if(letters)DestroyImmediate(letters);
        if(font&&!UnityEditor.EditorUtility.IsPersistent(font))DestroyImmediate(font);
    }
#endif
    void Start(){
        Application.targetFrameRate=75;
        CreateInterior();
        body=new GameObject("Игрок").AddComponent<CharacterController>();body.radius=.24f;body.height=1.78f;body.center=Vector3.up*.90f;body.stepOffset=.22f;
        body.transform.position=new(-1.44f,.04f,-1.96f);
        eye=Lens("Глаза",0,0);eye.depth=-3;
        eye.transform.SetParent(body.transform);eye.transform.localPosition=Vector3.up*1.61f;
        still=Lens("Полароид",0,0);still.depth=-2;still.enabled=false;
        still.transform.position=new(-.38f,1.91f,-1.12f);still.transform.LookAt(new Vector3(-1.73f,1.42f,2.7f));still.fieldOfView=43;
        var tv=Lens("Видеосигнал",0,0);tv.cullingMask=1<<5;tv.depth=2;
        var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.layer=5;quad.GetComponent<Collider>().enabled=false;
        quad.transform.position=Vector3.forward;quad.name="Эмуляция плёнки";
        tape=new Material(Resources.Load<Shader>("Tape"));quad.GetComponent<Renderer>().sharedMaterial=tape;
        testing=System.Environment.GetCommandLineArgs().Contains("-darkroomTest");
        PrepareCues();
        Lock(!testing);
        if(testing){
            tv.targetTexture=new RenderTexture(1440,810,24);
            StartCoroutine(Check(tv));
        }
    }
    void Lock(bool on){Cursor.lockState=on?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!on;}
    void OnApplicationFocus(bool state){if(!state&&body&&!testing){paused=true;Lock(false);}}
    bool Near(){
        if(phase>=6)return false;
        foreach(var tr in targets[phase]){
            var v=tr.position-eye.transform.position;
            if(v.magnitude<2.32f&&Vector3.Dot(v.normalized,eye.transform.forward)>.69f&&
              ((phase!=2&&phase!=3)||body.transform.position.z>3.1f)&&(phase!=4||body.transform.position.z<2.8f))return true;
        }
        return false;
    }
    void Update(){
        if(live==null||Mathf.Abs(live.width/(float)live.height-Screen.width/(float)Screen.height)>.01f){
            if(live)live.Release();
            live=new RenderTexture(Mathf.RoundToInt(900f*Screen.width/Screen.height),900,24);
            eye.targetTexture=live;tape.mainTexture=live;
        }
        var k=Keyboard.current;var m=Mouse.current;float dt=Time.deltaTime;
        if(!testing&&k!=null&&m!=null){
            if(k.escapeKey.wasPressedThisFrame){
                if(inspect)LowerPrint();
                else{paused=!paused;Lock(!paused);}
            }
            if(k.vKey.wasPressedThisFrame)effects=!effects;
            if(k.hKey.wasPressedThisFrame)hidden=!hidden;
            if(k.rKey.wasPressedThisFrame&&(paused||phase==7)){SceneManager.LoadScene(gameObject.scene.name);return;}
            if((paused||phase==7)&&k.qKey.wasPressedThisFrame)Quit();
            if(paused && k.mKey.wasPressedThisFrame)scareVolume=scareVolume>.4f?.2f:scareVolume>0?0:.46f;
            if(!paused&&!printing&&phase<7){
                if(inspect){
                    if(k.eKey.wasPressedThisFrame||k.tabKey.wasPressedThisFrame||m.leftButton.wasPressedThisFrame)LowerPrint();
                    if(k.aKey.wasPressedThisFrame)index=(index+prints.Count-1)%prints.Count;
                    if(k.dKey.wasPressedThisFrame)index=(index+1)%prints.Count;
                }else{
                    if(Cursor.lockState!=CursorLockMode.Locked)Lock(true);
                    var d=m.delta.ReadValue();yaw+=d.x*.105f;pitch=Mathf.Clamp(pitch-d.y*.105f,-82,82);
                    Vector2 dir=new((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
                    float speed=k.leftShiftKey.isPressed?4.65f:2.55f;
                    Walk(dir,speed,dt);
                    if(k.fKey.wasPressedThisFrame)torch=!torch;
                    if(k.tabKey.wasPressedThisFrame&&prints.Count>0)inspect=true;
                    else if((k.eKey.wasPressedThisFrame||m.leftButton.wasPressedThisFrame)&&Near())Use();
                }
            }
        }
        eye.transform.rotation=Quaternion.Euler(pitch,yaw,0);
        if(!paused){
            elapsed+=dt;rip=Mathf.Max(0,rip-dt*2.35f);

            AdvanceCue(dt);
        }
        Shader.SetGlobalVector("_Guest",person.activeSelf?(Vector4)person.transform.position+new Vector4(0,0,0,1):Vector4.zero);
        rain.volume=paused?.16f:.55f;
        var pos=eye.transform.position;var fw=eye.transform.forward;
        Shader.SetGlobalVector("_Eye",pos);Shader.SetGlobalVector("_Beam",new Vector4(fw.x,fw.y,fw.z,torch&&!printing?1:0));
        letters.mainTexture=font.material.mainTexture;
        Shader.SetGlobalFloat("_LabPower",phase>=3?1:0);
        Shader.SetGlobalFloat("_Fault",phase>=5?.74f:phase==4?.31f:0);
        tape.SetFloat("_Amount",effects?1:0);tape.SetFloat("_Rip",rip);
    }
    void Walk(Vector2 dir,float speed,float dt){
        var motion=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new(dir.x,0,dir.y),1)*speed;
        body.Move((motion+Vector3.down*2)*dt);
        if(motion.sqrMagnitude>.01f)Footfall(dt*motion.magnitude);
        bob+=dt*motion.magnitude*3.4f;
        eye.transform.localPosition=Vector3.up*(1.61f+.012f*Mathf.Sin(bob));
    }
    void Use(){
        Mechanical(phase switch{0=>"foley",3=>"motor",4=>"impact",_=>"click"},targets[phase][0].position,.58f);

        switch(phase){
            case 0:sign.SetActive(false);parent=transform;Label("ЗАКРЫТО",0,1.6f,-2.75f,.146f,ivory,180);break;
            case 1:targets[1][0].parent.gameObject.SetActive(false);break;
            case 2:strip.sharedMaterial=Finish(red,8);targets[2][0].GetComponent<Renderer>().sharedMaterial=Finish(red,6);break;
            case 3:StartCoroutine(Print());return;
            case 4:HideVisitor();shelf.SetActive(false);door.SetActive(true);break;
            case 5:door.SetActive(false);SetVisitor(new(-2,0,8.06f),0);break;
        }
        phase++;
    }
    IEnumerator Print(){
        if(encounter!=Encounter.Quiet)HideVisitor();
        printing=true;
        var photo=new RenderTexture(768,576,24);
        int n=prints.Count;
        for(float t=0;t<1;t+=Time.deltaTime*1.15f){sheet.localPosition=new(2.22f,1.2f,5.95f-.44f*t);yield return null;}
        shelf.SetActive(n==0);door.SetActive(n>0);if(n==2)SetVisitor(new(-2,0,2.1f),-26,-6,0,4);
        still.targetTexture=photo;still.enabled=true;
        if(testing)still.Render();
        yield return new WaitForEndOfFrame();
        still.enabled=false;still.targetTexture=null;
        shelf.SetActive(true);door.SetActive(false);person.SetActive(false);
        prints.Add(photo);index=n;inspect=true;printing=false;rip=.1f;
        sheet.localPosition=new(2.22f,1.2f,5.95f);
        if(n==2)phase=4;
    }
    void Quit(){
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void OnDestroy(){
        if(!Application.isPlaying && !body)return;
        Shader.SetGlobalVector("_Guest",Vector4.zero);
        if(live)live.Release();foreach(var p in prints)p.Release();
        foreach(var m in materials.Values)Destroy(m);
        foreach(var mesh in customMeshes)Destroy(mesh);
        if(baked)Destroy(baked);
        if(tape)Destroy(tape);
        if(letters)Destroy(letters);
        Lock(false);
    }
    GUIStyle textStyle;
    void RectFill(float x,float y,float w,float h,Color c){GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;}
    void Txt(string s,float x,float y,float w,int size,string color="fff5de",TextAnchor a=TextAnchor.MiddleCenter){
        textStyle.fontSize=size;textStyle.alignment=a;
        var r=new Rect(x,y,w,size*1.55f);
        textStyle.normal.textColor=new Color(0,0,0,.92f);GUI.Label(r,s,textStyle);
        r.y-=2;textStyle.normal.textColor=Col(color);GUI.Label(r,s,textStyle);
    }
    void OnGUI(){
        if(Event.current.type!=EventType.Repaint||!body)return;
        textStyle??=new GUIStyle(GUI.skin.label){font=Resources.Load<Font>(night+"ibmplexmono"),padding=new RectOffset()};
        float scale=Screen.height/720f,W=Screen.width/scale,C=W/2;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        var dark=new Color(.015f,.012f,.02f,.81f);
        if(paused||phase==7){
            RectFill(0,0,W,720,dark);
            Txt(phase==7?"НА СНИМКЕ НАС ДВОЕ":"П Р О Я В О Ч Н А Я",0,232,W,42);
            Txt(phase==7?"04  /  Негатив оставлен в архиве":"WASD   идти     Shift   бег     E   действие     F   фонарик",0,326,W,21);
            Txt(phase==7?"R   ещё раз     Q   выйти":"Tab   снимки     V   VHS     H   интерфейс",0,375,W,18,mint);
            if(phase!=7)Txt("Esc   вернуться      R   сначала      Q   выход",0,482,W,18);
            if(paused)Txt("M   /   Шаги вдалеке   "+(scareVolume==0?"выкл":scareVolume<.4f?"тихо":"обычно"),0,539,W,16,"bcb397");
            return;
        }

        if(inspect&&prints.Count>0){
            RectFill(0,0,W,720,dark);
            RectFill(C-326,55,652,566,Col("e6dac1"));
            GUI.DrawTexture(new Rect(C-310,71,620,465),prints[index]);
            Txt("№ 0"+(index+1)+"    /    "+notes[index],C-310,558,620,23,"663429");
            Txt("A / D    листать             E    убрать снимок",0,652,W,19);
            return;
        }
        if(hidden)return;
        RectFill(28,26,6,6,effects?Col("ff6552"):Color.gray);
        Txt((effects?"REC":"RAW")+"    23 : "+(47+(int)elapsed/60)%60+" : "+((int)elapsed%60).ToString("00"),45,17,200,16,"faf1dc",TextAnchor.MiddleLeft);
        Txt("ПРОЯВОЧНАЯ    /    04",W-268,17,240,16,"ddd1b8",TextAnchor.MiddleRight);
        RectFill(C-2,358,4,4,Color.white);
        string task=tasks[phase]+(phase==3?"   "+prints.Count+" / 3":"");
        RectFill(24,640,527,56,dark);RectFill(24,640,3,56,Col("e2ae69"));
        Txt(task,42,651,505,20,"fff4d3",TextAnchor.MiddleLeft);
        if(W>1030)Txt("F  свет     V  VHS     Tab  фото     Esc  меню",W-470,662,441,16,"ede5d8",TextAnchor.MiddleRight);
        if(printing||Near()){
            RectFill(C-192,467,384,47,dark);
            Txt(printing?"Идёт печать…":"[ E ]    "+actions[phase],0,475,W,20,mint);
        }
        if(phase==0&&elapsed<14)Txt("WASD    движение      Shift    бег      Мышь    обзор",0,576,W,18);
    }
    IEnumerator Check(Camera output){
        Application.runInBackground=true;
        var path=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        IEnumerator Capture(string name){
            yield return new WaitForEndOfFrame();
            if(!inspect){eye.Render();output.Render();}
            var source=inspect?prints[index]:output.targetTexture;
            var previous=RenderTexture.active;
            RenderTexture.active=source;
            var frame=new Texture2D(source.width,source.height,TextureFormat.RGB24,false);
            frame.ReadPixels(new Rect(0,0,source.width,source.height),0,0);
            frame.Apply();
            if(!frame.GetPixels32().Any(p=>p.r>20||p.g>20||p.b>20)){
                Debug.LogError("Empty frame: "+name);
                Application.Quit(2);
                yield break;
            }
            RenderTexture.active=previous;
            File.WriteAllBytes(Path.Combine(path,name+".png"),frame.EncodeToPNG());
            Destroy(frame);
        }
        yield return new WaitForSeconds(.65f);
        yield return Capture("hall");
        hidden=true;
        yaw=-21;pitch=12;
        yield return new WaitForSeconds(.18f);
        yield return Capture("desk");
        yaw=67;pitch=4;
        yield return new WaitForSeconds(.18f);
        yield return Capture("waiting");
        yaw=170;pitch=0;
        yield return new WaitForSeconds(.18f);
        yield return Capture("window");
        hidden=false;
        yield return new WaitForSeconds(.4f);
        void Place(float x,float z,int i){
            body.enabled=false;body.transform.position=new(x,.02f,z);body.enabled=true;
            var target=targets[i][0].position;
            var angle=Quaternion.LookRotation(target-eye.transform.position).eulerAngles;
            yaw=angle.y;pitch=angle.x;eye.transform.rotation=Quaternion.Euler(pitch,yaw,0);
            if(!Near())throw new System.Exception("Cannot interact at "+i);
        }
        void Look(Vector3 target){
            var rot=Quaternion.LookRotation(target-eye.transform.position);
            yaw=rot.eulerAngles.y;pitch=rot.eulerAngles.x;eye.transform.rotation=rot;
        }
        void Require(bool ok,string reason){
            if(!ok){Debug.LogError("Check failed: "+reason);Application.Quit(3);}
        }
        Place(0,-1.62f,0);Use();
        yield return new WaitForSeconds(.96f);
        Require(encounter==Encounter.Watching,"visitor not waiting");
        Look(new(1.34f,1.53f,3.44f));
        yield return Capture("peek");
        yield return new WaitForSeconds(.88f);
        Require(!person.activeSelf,"visitor did not retreat");
        yield return Capture("empty");
        Place(-.5f,-1,1);Use();
        Require(!person.activeSelf,"counter triggered a scare");
        body.enabled=false;body.transform.position=new(-2,.02f,1.14f);body.enabled=true;Look(new(-2,1.34f,2.4f));
        yield return Capture("tickets");
        body.enabled=false;body.transform.position=new(.04f,.02f,1.92f);body.enabled=true;Look(new(0,1.98f,2.82f));
        yield return Capture("clock");
        body.enabled=false;body.transform.position=new(2.28f,.02f,1.1f);body.enabled=true;Look(new(3.43f,.74f,2.04f));
        yield return Capture("plant");
        Place(1.35f,4.2f,2);Use();
        Require(!person.activeSelf,"switch triggered a scare");
        Place(2.12f,4.28f,3);
        yield return new WaitForSeconds(.5f);yield return Capture("lab");
        yield return new WaitForSeconds(.3f);
        for(int j=0;j<3;j++){
            Use();while(printing)yield return null;
            yield return new WaitForSeconds(.28f);
            yield return Capture("print"+j);
            yield return new WaitForSeconds(.3f);LowerPrint();
        }
        Require(!person.activeSelf,"print triggered a scare");
        rest=0;
        yield return new WaitForSeconds(.45f);
        Require(!crossed,"crossing before turning");
        Look(new(1.51f,1.41f,2.85f));
        yield return new WaitForSeconds(.29f);
        Require(encounter==Encounter.Crossing,"no crossing");
        yield return Capture("cross");
        yield return new WaitForSeconds(1.1f);
        Require(!person.activeSelf,"crossing did not finish");
        Place(-2,1.14f,4);Use();Place(-2,1.14f,5);Use();pitch=0;yaw=0;
        yield return new WaitForSeconds(.6f);yield return Capture("end");
        for(int j=0;j<220&&phase!=7;j++){Walk(Vector2.up,3,.016f);yield return null;}
        Debug.Log("DARKROOM TEST: "+phase+" prints="+prints.Count+" position="+body.transform.position);
        Application.Quit(phase==7&&departed&&prints.Count==3?0:1);
    }
}
