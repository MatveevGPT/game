using UnityEngine;
using System.Collections.Generic;

public abstract partial class DarkroomRuntime {
    readonly Dictionary<string,AudioClip> clips=new();
    AudioSource rain,feet,mechanism,sting;
    float nextStep;
    float scareVolume=.46f;
    Transform stork,doll,actor;
    int seen, cue=-1;
    float cueTime,shock;
    bool struck;

    AudioSource Speaker(Transform holder,float spatial){
        var source=holder.gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.spatialBlend=spatial;
        source.rolloffMode=AudioRolloffMode.Logarithmic;
        source.minDistance=1.3f;
        source.dopplerLevel=0;
        return source;
    }
    void PrepareCues(){
        foreach(var name in new[]{"rain","steps","click","foley","cry","impact","motor"}){
            clips[name]=Resources.Load<AudioClip>(night+name);
            if(!clips[name])throw new System.Exception("Missing sound: "+name);
        }
        eye.gameObject.AddComponent<AudioListener>();
        rain=Speaker(transform,0);rain.clip=clips["rain"];rain.loop=true;rain.volume=.55f;rain.Play();
        feet=Speaker(body.transform,.45f);
        mechanism=Speaker(new GameObject("Фотомеханизм").transform,.93f);
        distant=Speaker(new GameObject("Шаги за стеной").transform,1);
        armedAt=testing?0:Random.Range(.6f,2.4f);
        noticeDelay=testing?.14f:Random.Range(.12f,.29f);
        crossingDelay=testing?.26f:Random.Range(.24f,1.14f);
        exitAt=testing?3.45f:Random.Range(3.2f,4.7f);
        sting=Speaker(eye.transform,0);
        Group("Ночная смена • видения");
        stork=Model("Archivist",Vector3.zero,1,180);
        doll=Model("Oracle",Vector3.zero,1,180);
        birdRig=new Automaton(stork,true);dollRig=new Automaton(doll,false);
        hallRig=new Automaton(person.transform.Find("Archivist"),true);
        stork.gameObject.SetActive(false);doll.gameObject.SetActive(false);
    }
    void Mechanical(string clip,Vector3 position,float volume){
        mechanism.transform.position=position;
        mechanism.PlayOneShot(clips[clip],volume);
    }
    void Footfall(float distance){
        nextStep-=distance;
        if(nextStep>0)return;
        nextStep=.87f;
        feet.pitch=1.01f+.075f*Mathf.Sin(3.91f*bob);
        feet.PlayOneShot(clips["steps"],.65f);
    }
    void Cue(int id){
        if(!ScriptedShow || cue>=0 || (seen & (1<<id))!=0)return;
        cue=id;cueTime=0;struck=false;
        actor=id==1||id==3?doll:stork;
    }
    // Each mesh is authored in puppet space. Apply parent motion about the actual
    // joint, then rotate the child about its own offset pivot.
    sealed class Automaton {
        readonly Transform head,jaw;
        readonly Transform[] eyes=new Transform[2],arms=new Transform[2],wrists=new Transform[2],
                             legs=new Transform[2],rings=new Transform[2];
        readonly bool bird;
        readonly Vector3 neck;
        public Automaton(Transform model,bool isBird){
            bird=isBird;
            Transform Need(string name)=>model.Find(name)??throw new System.Exception(model.name+" missing "+name);
            neck=bird?new(0,1.986f,.15f):new(0,0,.05f);
            head=Need("Skull");jaw=Need("Mandible");
            for(int i=0;i<2;i++){
                string side=i==0?"L":"R";
                eyes[i]=Need("Optic"+side);
                if(bird){
                    arms[i]=Need("Arm"+side);
                    wrists[i]=Need("Wrist"+side);
                    legs[i]=Need("Leg"+side);
                }else rings[i]=Need("Ring"+side);
            }
        }
        static void Pose(Transform part,Vector3 centre,Quaternion parent,Vector3 joint,Quaternion rotation){
            var q=parent*rotation;
            part.SetLocalPositionAndRotation(centre+parent*(joint-centre)-q*joint,q);
        }
        public void Animate(Quaternion look,float gape,float glance,float swing,float reach,float stride,float phase){
            Pose(head,neck,look,neck,Quaternion.identity);
            Vector3 chin=bird?new(0,1.90f,.19f):new(0,-.08f,.1f);
            Pose(jaw,neck,look,chin,Quaternion.Euler(gape,0,0));
            for(int i=0;i<2;i++){
                float s=i==0?1:-1;
                Vector3 socket=bird?new(s*.12f,1.987f,.245f):new(s*.087f,.015f,.196f);
                Pose(eyes[i],neck,look,socket,Quaternion.Euler(3*swing,glance-s*3,0));
                if(!bird){
                    Pose(rings[i],neck,look,new(.20f*s,-.068f,.045f),Quaternion.Euler(9*swing,0,16*swing));
                    continue;
                }
                // FBX importer reflects the X axis. L has positive local X in Unity.
                Vector3 shoulder=new(s*.299f,1.437f,0),elbow=new(s*.399f,1.062f,-.005f);
                float delayed=reach*(i==0?1:.76f);
                var upper=Quaternion.Euler(-9-delayed*62+s*stride*23,0,s*(6+delayed*11+3*swing));
                Pose(arms[i],shoulder,upper,shoulder,Quaternion.identity);
                Pose(wrists[i],shoulder,upper,elbow,Quaternion.Euler(-4-32*delayed-8*swing,0,-s*6));
                Vector3 hip=new(.133f*s,.79f,0);
                Pose(legs[i],hip,Quaternion.Euler(-s*stride*22,0,0),hip,Quaternion.identity);
                legs[i].localPosition+=Vector3.up*(Mathf.Max(0,s*Mathf.Cos(phase))*.048f*Mathf.Abs(stride));
            }
        }
    }
    Automaton birdRig,dollRig,hallRig;
    void WatchCorridor(){
        var toEye=eye.transform.position-person.transform.position;
        float glance=Mathf.Clamp(Mathf.Atan2(-toEye.x,-toEye.z)*Mathf.Rad2Deg,-38,38);
        float tick=elapsed-clock;
        float wake=Mathf.SmoothStep(0,1,(tick-.56f)*2);
        float f=Mathf.Sin(tick*2.35f);
        hallRig.Animate(Quaternion.Euler(17-13*wake+1.3f*f,glance*wake,12-19*wake+f),
            4+f*3,glance*(1-wake),f,.08f*wake,0,0);
    }
    void AdvanceCue(float dt){
        if(!ScriptedShow){AdvanceVisitor(dt);return;}
        if(phase==6&&(cue<0||!struck))WatchCorridor();
        if(cue<0)return;
        cueTime+=dt;
        float lead=cue switch{0=>.42f,1=>.57f,2=>.31f,3=>.18f,_=>.12f};
        float duration=cue switch{0=>.65f,1=>.91f,2=>.86f,3=>.94f,_=>1.32f};
        float t=(cueTime-lead)/duration;
        if(t<0)return;
        if(!struck){
            if(cue==4)person.SetActive(false);
            struck=true;seen|=1<<cue;
            actor.gameObject.SetActive(true);
            sting.pitch=cue switch{0=>.83f,1=>.65f,2=>1.02f,3=>.78f,_=>.68f};
            sting.PlayOneShot(clips[cue switch{0=>"impact",1=>"click",2=>"cry",3=>"motor",_=>"cry"}],scareVolume);
            rip=.42f;
        }
        float r=Mathf.Max(0,t-.33f);
        float servo=Mathf.Sin(29*r)*Mathf.Exp(-7*r);
        float attack=Mathf.SmoothStep(0,1,Mathf.Clamp01(t*2.7f));
        float vanish=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.75f)*4));
        shock=(1-vanish)*(.6f+.4f*attack);
        float x=0,y=0,z=.7f,turn=0,tilt=0,opening=0;
        switch(cue){
            case 0: // A profile cuts across the shop window.
                x=Mathf.Lerp(-1.32f,1.26f,t);y=.055f*Mathf.Cos(t*12);z=.94f-.18f*Mathf.Sin(Mathf.PI*t);
                turn=-43;tilt=13;opening=17;break;
            case 1: // The fortune teller rises from below the counter.
                y=Mathf.Lerp(-.86f,.028f,attack)+servo*.062f-vanish*.9f;z=.69f-.14f*attack;
                turn=13-25*attack;tilt=21-36*attack;opening=31*attack;break;
            case 2: // The photographer leans into the safelight.
                x=.67f*(1-attack)+.09f-.045f*servo;z=1.06f-.35f*attack;
                turn=26;tilt=-37*attack;opening=33*attack;break;
            case 3: // A skewed portrait snaps into alignment.
                z=.79f-.34f*attack;tilt=Mathf.Lerp(93,-8,attack);opening=42*attack;
                x=-.13f*(1-attack);turn=-9;break;
            case 4: // The corridor figure rushes up to the lens.
                z=1.76f-1.09f*attack;turn=-11+10*Mathf.Sin(t*10);
                tilt=12*Mathf.Cos(t*12);opening=49*attack;break;
        }
        bool bird=actor==stork;
        var origin=new Vector3(0,bird?1.986f:0,bird?.15f:.05f);
        var facing=eye.transform.rotation*Quaternion.Euler(0,180+turn,0);
        // Keep the puppet between the lens and nearby colliders, including the switch.
        float scale=1;
        if(Physics.Raycast(eye.transform.position,eye.transform.forward,out var hit,3,1,QueryTriggerInteraction.Ignore))
            scale=Mathf.Clamp(hit.distance/(z+.36f),.17f,1);
        actor.localScale=Vector3.one*scale;
        actor.rotation=facing;
        actor.position=eye.transform.position+(eye.transform.rotation*new Vector3(x,y,z)-facing*origin)*scale;
        float reach=Mathf.SmoothStep(0,1,(t-.09f)*2.87f);
        float gait=t*12.566f;
        if(cue==4){
            float approach=Mathf.SmoothStep(0,1,t*1.98f);
            var rush=actor.position;
            actor.position=Vector3.Lerp(person.transform.position,rush,approach)
                +Vector3.up*(.031f*Mathf.Abs(Mathf.Sin(gait))*(1-approach));
            actor.rotation=Quaternion.Slerp(Quaternion.Euler(0,180,0),facing,approach);
        }
        float swivel=cue==0?35*attack:-turn*.54f*attack;
        float catchUp=Mathf.Sin(t*17)*3+servo*9;
        var headPose=Quaternion.Euler(-6+catchUp,swivel,tilt+servo*11);
        float bite=Mathf.SmoothStep(0,1,(t-.17f)*5.2f)*(1-.69f*Mathf.Exp(-Mathf.Pow((t-.615f)/.077f,2)));
        float aim=Mathf.Lerp(cue%2==0?23:-24,-turn*.28f,Mathf.SmoothStep(0,1,t*5.7f));
        float pull=cue switch{0=>.20f,2=>.71f,4=>1f,_=>0f};
        (bird?birdRig:dollRig).Animate(headPose,Mathf.Clamp(opening*bite+6*servo,0,51),aim,
            Mathf.Sin(t*12-1.6f)*Mathf.Exp(-1.7f*t),pull*reach,cue==4?Mathf.Sin(gait):0,gait);
        if(t>=1){
            actor.gameObject.SetActive(false);
            if(cue==4){phase=7;clock=elapsed;Lock(false);}
            cue=-1;shock=0;
        }
    }
    void LowerPrint(){
        inspect=false;
        if(prints.Count==3&&phase==4)Cue(3);
    }
}
