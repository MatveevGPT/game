using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;



public abstract partial class DarkroomRuntime : MonoBehaviour {
    CharacterController body;
    const int FloorLayer=4; // Water layer reserved here for the reflective surface.
    Camera eye,still,mirror;
    RenderTexture reflection;
    Material tape;
    RenderTexture live;
    readonly List<RenderTexture> prints=new();
    int phase,index;
    float yaw=19,pitch=2.2f,rip,clock,bob,elapsed;
    bool paused,effects=true,printing,inspect,torch,testing,watching,hidden;
    readonly string[] tasks={"Перевернуть табличку на входе","Забрать конверт с красной лентой на стойке","Включить рубильник слева в проявочной","Напечатать снимок в проявочной","Осмотреть стеллаж за кассой","Открыть дверь 04","Дойти до конца коридора","Смена окончена"};
    readonly string[] actions={"Перевернуть табличку","Взять конверт № 04","Включить красный свет","Запустить печать","Отодвинуть стеллаж","Открыть дверь"};
    readonly string[] notes={"Странно. Это наш зал.","За стойкой нет двери.","Он смотрит прямо в объектив."};
    Camera Lens(string name,int w,int h){
        var cam=new GameObject(name).AddComponent<Camera>();
        cam.cullingMask=1|(1<<FloorLayer);cam.nearClipPlane=.035f;cam.farClipPlane=32;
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
    bool ScriptedShow;
#if UNITY_EDITOR
    public const string ReviewKey="Darkroom.WatchOnce";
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
        if(contactVolume)DestroyImmediate(contactVolume);
        if(indirectVolume)DestroyImmediate(indirectVolume);
        if(letters)DestroyImmediate(letters);
        if(font&&!UnityEditor.EditorUtility.IsPersistent(font))DestroyImmediate(font);
    }
#endif
    void Start(){
        Application.targetFrameRate=75;
        CreateInterior();
        body=new GameObject("Игрок").AddComponent<CharacterController>();body.radius=.24f;body.height=1.78f;body.center=Vector3.up*.90f;body.stepOffset=.22f;
        body.transform.position=new(-1.86f,.04f,-2.36f);
        eye=Lens("Глаза",0,0);eye.allowHDR=true;eye.depth=-3;
        eye.transform.SetParent(body.transform);eye.transform.localPosition=Vector3.up*1.61f;
        mirror=Lens("Отражение в лаке",0,0);
        mirror.depth=-5;mirror.cullingMask=1;mirror.allowHDR=true;
        still=Lens("Полароид",0,0);still.depth=-2;still.enabled=false;
        still.transform.position=new(-.38f,1.91f,-1.12f);still.transform.LookAt(new Vector3(-1.73f,1.42f,2.7f));still.fieldOfView=43;
        var tv=Lens("Видеосигнал",0,0);tv.cullingMask=1<<5;tv.depth=2;
        var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.layer=5;quad.GetComponent<Collider>().enabled=false;
        quad.transform.position=Vector3.forward;quad.name="Эмуляция плёнки";
        tape=new Material(Resources.Load<Shader>("Tape"));quad.GetComponent<Renderer>().sharedMaterial=tape;
        testing=System.Environment.GetCommandLineArgs().Contains("-darkroomTest");
        watching=testing&&System.Environment.GetCommandLineArgs().Contains("-darkroomWatch");
#if UNITY_EDITOR
        if(UnityEditor.SessionState.GetBool(ReviewKey,false)){
            UnityEditor.SessionState.EraseBool(ReviewKey);
            testing=watching=true;
        }
#endif
        ScriptedShow=watching || (testing && !System.Environment.GetCommandLineArgs().Contains("-darkroomVisitorTest"));
        PrepareCues();
        Lock(!testing);
        if(testing){
            if(watching){
                // Leave the display camera live. Only the second camera writes to disk.
                tv=Instantiate(tv);
                tv.name="Камера проверки";
                tv.enabled=false;
                scareVolume=.2f;
            }
            tv.targetTexture=new RenderTexture(1440,810,24);
            StartCoroutine(ScriptedShow ? Check(tv) : VisitorTest(tv));
            StartCoroutine(ReviewTimeout());
        }
    }
    void Lock(bool on){Cursor.lockState=on?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!on;}
    void OnApplicationFocus(bool state){if(!state&&body&&!testing){paused=true;Lock(false);}}
    bool Near(){
        if(phase>=6)return false;
        foreach(var tr in targets[phase]){
            var v=tr.position-eye.transform.position;
            if(v.magnitude<2.32f&&Vector3.Dot(v.normalized,eye.transform.forward)>.69f&&
              (phase!=3||body.transform.position.z>3.1f)&&(phase!=4||body.transform.position.z<2.8f))return true;
        }
        return false;
    }
    void LateUpdate(){
        if(!reflection)return;
        Vector3 foot=person.transform.position;
        Shader.SetGlobalVector("_Visitor",new Vector4(foot.x,foot.y,foot.z,person.activeSelf?1:0));
        var pose=eye.transform;
        var pos=pose.position;
        pos.y=-pos.y;
        mirror.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(Vector3.Reflect(pose.forward,Vector3.up)));
        mirror.fieldOfView=eye.fieldOfView;
        mirror.aspect=eye.aspect;
        Shader.SetGlobalMatrix("_FloorVP",mirror.projectionMatrix*mirror.worldToCameraMatrix);
        Shader.SetGlobalTexture("_FloorView",reflection);
    }
    void Update(){
        int height=Mathf.Clamp(Screen.height,900,1080);
        int width=Mathf.Max(6,Mathf.RoundToInt((float)height*Screen.width/Mathf.Max(1,Screen.height)));
        if(live==null||live.height!=height||live.width!=width){
            if(live){eye.targetTexture=null;live.Release();Destroy(live);}
            if(reflection){mirror.targetTexture=null;reflection.Release();Destroy(reflection);}
            live=new RenderTexture(width,height,24,RenderTextureFormat.ARGBHalf){
                useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp
            };
            eye.targetTexture=live;tape.mainTexture=live;
            reflection=new RenderTexture(width/3,height/3,24,RenderTextureFormat.ARGBHalf){
                useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp
            };
            mirror.targetTexture=reflection;
        }
        var k=Keyboard.current;var m=Mouse.current;float dt=Time.deltaTime;
        if(watching && k!=null && k.escapeKey.wasPressedThisFrame){Quit();return;}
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
            if(!paused&&!printing&&phase<7&&cue<0){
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
            if(phase==6&&body.transform.position.z>6.36f)Cue(4);
            AdvanceCue(dt);
            fan.Rotate(Vector3.up,dt*(phase>=5?12:48),Space.Self);
        }
        Shader.SetGlobalFloat("_RotorAngle",fan.eulerAngles.y*Mathf.Deg2Rad);
        Shader.SetGlobalFloat("_Panic",shock);
        tape.SetFloat("_Event",cue);
        eye.fieldOfView=64+7*shock;
        rain.volume=paused?.16f:.55f-.45f*shock;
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
        rip=.42f;
        Mechanical(phase switch{0=>"foley",3=>"motor",4=>"impact",_=>"click"},targets[phase][0].position,.58f);
        if(phase<=2)Cue(phase);
        switch(phase){
            case 0:sign.SetActive(false);parent=transform;Label("ЗАКРЫТО",0,1.6f,-2.75f,.146f,ivory,180);break;
            case 1:targets[1][0].parent.gameObject.SetActive(false);break;
            case 2:strip.sharedMaterial=Finish(red,8);targets[2][0].GetComponent<Renderer>().sharedMaterial=Finish(red,6);break;
            case 3:StartCoroutine(Print());return;
            case 4:if(!ScriptedShow)HideVisitor();shelf.SetActive(false);door.SetActive(true);rip=1;break;
            case 5:clock=elapsed;door.SetActive(false);person.transform.rotation=Quaternion.identity;person.transform.position=new(-2,0,8.06f);person.SetActive(ScriptedShow);rip=1;break;
        }
        phase++;
    }
    IEnumerator Print(){
        if(!ScriptedShow){
            if(encounter!=Encounter.Quiet)HideVisitor();
            person.transform.SetPositionAndRotation(new(-2,0,2.1f),Quaternion.Euler(0,-28,0));
            Pose(0,0,0);
        }
        printing=true;
        var photo=new RenderTexture(768,576,24);
        int n=prints.Count;
        for(float t=0;t<1;t+=Time.deltaTime*1.15f){sheet.localPosition=new(2.22f,1.2f,5.95f-.44f*t);yield return null;}
        shelf.SetActive(n==0);door.SetActive(n>0);person.SetActive(n==2);
        still.targetTexture=photo;still.enabled=true;
        if(testing)still.Render();
        yield return new WaitForEndOfFrame();
        still.enabled=false;still.targetTexture=null;
        shelf.SetActive(true);door.SetActive(false);person.SetActive(false);
        prints.Add(photo);index=n;inspect=true;printing=false;rip=.76f;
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
        Shader.SetGlobalFloat("_Panic",0);
        Shader.SetGlobalFloat("_RotorAngle",0);
        Shader.SetGlobalTexture("_FloorView",null);
        Shader.SetGlobalVector("_Visitor",Vector4.zero);
        if(mirror)mirror.targetTexture=null;
        if(eye)eye.targetTexture=null;
        if(reflection){reflection.Release();Destroy(reflection);}
        if(live){live.Release();Destroy(live);}
        foreach(var p in prints)p.Release();
        foreach(var m in materials.Values)Destroy(m);
        foreach(var mesh in customMeshes)Destroy(mesh);
        if(baked)Destroy(baked);
        if(contactVolume)Destroy(contactVolume);
        if(indirectVolume)Destroy(indirectVolume);
        if(tape)Destroy(tape);
        if(letters)Destroy(letters);
        Lock(false);
    }
    GUIStyle textStyle;
    void RectFill(float x,float y,float w,float h,Color c){GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;}
    void Txt(string s,float x,float y,float w,int size,string color="fff5de",TextAnchor a=TextAnchor.MiddleCenter){
        textStyle.wordWrap=false;
        textStyle.fontSize=size;textStyle.alignment=a;
        var width=textStyle.CalcSize(new GUIContent(s)).x;
        if(width>w)textStyle.fontSize=Mathf.Max(10,Mathf.FloorToInt(size*w/width));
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
            if(paused)Txt("M   /   Громкость испугов   "+(scareVolume==0?"выкл":scareVolume<.4f?"тихо":"обычно"),0,539,W,16,"bcb397");
            return;
        }
        if(shock>0)return;
        if(inspect&&prints.Count>0){
            RectFill(0,0,W,720,dark);
            RectFill(C-326,55,652,566,Col("e6dac1"));
            GUI.DrawTexture(new Rect(C-310,71,620,465),prints[index]);
            Txt("№ 0"+(index+1)+"    /    "+notes[index],C-310,558,620,23,"663429");
            Txt("A / D    листать             E    убрать снимок",0,652,W,19);
            return;
        }
        if(watching)Txt("АВТОПОКАЗ   /   Esc  остановить",0,17,W,15,mint);
        if(hidden)return;
        RectFill(28,26,6,6,effects?Col("ff6552"):Color.gray);
        Txt((effects?"REC":"RAW")+"    23 : "+(47+(int)elapsed/60)%60+" : "+((int)elapsed%60).ToString("00"),45,17,200,16,"faf1dc",TextAnchor.MiddleLeft);

        RectFill(C-2,358,4,4,Color.white);
        string task=tasks[phase]+(phase==3?"   "+prints.Count+" / 3":"");
        RectFill(24,653,2,27,Col("e2ae69"));
        Txt(task,42,652,505,18,"fff4d3",TextAnchor.MiddleLeft);
        if(W>1040 && elapsed<16)Txt("F свет    V VHS    Tab фото    Esc меню",W-470,662,441,16,"ede5d8",TextAnchor.MiddleRight);
        if(printing||Near()){
            RectFill(C-192,467,384,47,dark);
            Txt(printing?"Идёт печать…":"[ E ]    "+actions[phase],0,475,W,20,mint);
        }
        if(phase==0&&elapsed<10)Txt("WASD   движение     Shift   бег     Мышь   обзор",42,621,504,15,"e6d9c2",TextAnchor.MiddleLeft);
    }
    IEnumerator ReviewTimeout(){
        yield return new WaitForSecondsRealtime(135);
        Debug.LogError("Darkroom walkthrough timed out at phase "+phase);
        FinishTest(3);
    }
    IEnumerator Check(Camera output){
        Application.runInBackground=true;
        var path=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
#if UNITY_EDITOR
        path=Path.Combine(path,"Builds","EditorReview");
        Directory.CreateDirectory(path);
#endif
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
                RenderTexture.active=previous;
                Destroy(frame);
                FinishTest(2);
                yield break;
            }
            RenderTexture.active=previous;
            File.WriteAllBytes(Path.Combine(path,name+".png"),frame.EncodeToPNG());
            Destroy(frame);
        }
        WaitForSeconds Hold(float normal,float review)=>new WaitForSeconds(watching?review:normal);
        yield return Hold(.65f,3.8f);
        yield return Capture("hall");
        hidden=true;
        yaw=-21;pitch=12;
        yield return Hold(.18f,2.4f);
        yield return Capture("desk");
        yaw=67;pitch=4;
        yield return Hold(.18f,2.4f);
        yield return Capture("waiting");
        yaw=170;pitch=0;
        yield return Hold(.18f,2.4f);
        yield return Capture("window");
        hidden=false;
        yield return new WaitForSeconds(.4f);
        IEnumerator Face(Vector3 target){
            var aim=Quaternion.LookRotation(target-eye.transform.position).eulerAngles;
            float a=yaw,b=pitch;
            float duration=watching ? .18f+Mathf.Abs(Mathf.DeltaAngle(a,aim.y))*.004f : .03f;
            for(float t=0;t<1;t+=Time.deltaTime/duration){
                float k=Mathf.SmoothStep(0,1,t);
                yaw=Mathf.LerpAngle(a,aim.y,k);
                pitch=Mathf.LerpAngle(b,aim.x,k);
                yield return null;
            }
            yaw=aim.y;pitch=aim.x;
            eye.transform.rotation=Quaternion.Euler(pitch,yaw,0);
        }
        IEnumerator Visit(float x,float z,int i=-1){
            var goal=new Vector3(x,eye.transform.position.y,z);
            Vector3 Remaining()=>Vector3.ProjectOnPlane(goal-body.transform.position,Vector3.up);
            if(Remaining().magnitude>.06f)yield return Face(goal);
            float timeout=Time.realtimeSinceStartup+9;
            while(Remaining().magnitude>.06f){
                if(Time.realtimeSinceStartup>timeout)throw new System.Exception("Blocked path to "+goal);
                var dir=Remaining();
                yaw=Quaternion.LookRotation(dir).eulerAngles.y;
                float dt=Mathf.Min(.05f,Time.deltaTime);
                Walk(Vector2.up,2.55f,Mathf.Min(dt,dir.magnitude/2.55f));
                yield return null;
            }
            if(i<0)yield break;
            yield return Face(targets[i][0].position);
            if(!Near())throw new System.Exception("Cannot interact at "+i);
        }
        IEnumerator CheckCue(int id){
            if(cue!=id)throw new System.Exception("Cue missing "+id);
            while(cue>=0 && (!struck||shock<.996f))yield return null;
            if(cue<0)throw new System.Exception("Cue ended before peak");
            yield return Capture("cue"+id);
            while(cue>=0)yield return null;
        }
        // Inspect both sides of the aisle with the real collision controller.
        hidden=true;
        yield return Visit(.66f,-1.85f);
        yield return Face(new Vector3(-1.65f,.85f,.13f));
        yield return Hold(.18f,2.4f);
        yield return Capture("counter");
        yield return Visit(1.31f,-.48f);
        yield return Face(new Vector3(3.43f,.74f,-.24f));
        yield return Hold(.18f,2.4f);
        yield return Capture("settee");
        hidden=false;
        yield return Visit(0,-1.62f,0);yield return Hold(0,1.9f);Use();yield return CheckCue(0);
        yield return Visit(-.5f,-1,1);yield return Hold(0,2.3f);Use();yield return CheckCue(1);
        yield return Visit(1.35f,-1);
        yield return Visit(1.35f,4.2f,2);yield return Hold(0,2);Use();yield return CheckCue(2);
        yield return Visit(2.12f,4.28f,3);
        yield return Hold(.5f,2.4f);yield return Capture("lab");
        yield return new WaitForSeconds(.3f);
        for(int j=0;j<3;j++){
            Use();while(printing)yield return null;
            yield return Hold(.28f,2.1f);
            yield return Capture("print"+j);
            yield return new WaitForSeconds(.3f);LowerPrint();
        }
        yield return CheckCue(3);
        yield return Visit(1.48f,4.03f);
        yield return Visit(1.48f,1.14f);
        yield return Visit(-2,1.14f,4);yield return Hold(0,1.6f);Use();
        yield return Visit(-2,1.14f,5);yield return Hold(0,1.6f);Use();pitch=0;yaw=0;
        yield return Hold(.6f,2.6f);yield return Capture("end");
        float until=Time.realtimeSinceStartup+10;
        while(cue<0 && Time.realtimeSinceStartup<until){
            Walk(Vector2.up,2.55f,Mathf.Min(.05f,Time.deltaTime));
            yield return null;
        }
        yield return CheckCue(4);
        if(watching)yield return new WaitForSeconds(2);
        Debug.Log("DARKROOM TEST: "+phase+" cues="+seen+" prints="+prints.Count+" position="+body.transform.position);
        FinishTest(phase==7&&seen==31&&prints.Count==3?0:1);
    }
    void FinishTest(int code){
#if UNITY_EDITOR
        if(code!=0)Debug.LogError("Darkroom test failed ("+code+")");
        Quit();
#else
        Application.Quit(code);
#endif
    }

    IEnumerator VisitorTest(Camera output){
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
                FinishTest(2);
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
            if(!ok){Debug.LogError("Check failed: "+reason);FinishTest(3);}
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
        FinishTest(phase==7&&departed&&prints.Count==3?0:1);
    }
}
