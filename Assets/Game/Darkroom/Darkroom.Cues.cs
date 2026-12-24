using UnityEngine;
using System.Collections.Generic;

public abstract partial class DarkroomRuntime {
    readonly Dictionary<string,AudioClip> clips=new();
    AudioSource rain,feet,mechanism,sting;
    float nextStep;
    float scareVolume=.46f;
    Transform stork,doll,actor,skull,mandible;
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
        sting=Speaker(eye.transform,0);
        Group("Ночная смена • видения");
        stork=Model("Archivist",Vector3.zero,1,180);
        doll=Model("Oracle",Vector3.zero,1,180);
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
        if(cue>=0 || (seen & (1<<id))!=0)return;
        cue=id;cueTime=0;struck=false;
        actor=id==1||id==3?doll:stork;
        skull=actor.Find("Skull");mandible=actor.Find("Mandible");
        if(!skull||!mandible)throw new System.Exception("Invalid automaton rig");
        if(id==4)person.SetActive(false);
    }
    void PutPivot(Transform part,Vector3 hinge,Quaternion q){
        part.localRotation=q;
        part.localPosition=hinge-q*hinge;
    }
    void AdvanceCue(float dt){
        if(cue<0)return;
        cueTime+=dt;
        float lead=cue switch{0=>.42f,1=>.57f,2=>.31f,3=>.18f,_=>.12f};
        float duration=cue switch{0=>.49f,1=>.71f,2=>.66f,3=>.82f,_=>1.14f};
        float t=(cueTime-lead)/duration;
        if(t<0)return;
        if(!struck){
            struck=true;seen|=1<<cue;
            actor.gameObject.SetActive(true);
            sting.pitch=cue switch{0=>.83f,1=>.65f,2=>1.02f,3=>.78f,_=>.68f};
            sting.PlayOneShot(clips[cue switch{0=>"impact",1=>"click",2=>"cry",3=>"motor",_=>"cry"}],scareVolume);
            rip=.42f;
        }
        float attack=Mathf.SmoothStep(0,1,Mathf.Clamp01(t*2.7f));
        float vanish=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.75f)*4));
        shock=(1-vanish)*(.6f+.4f*attack);
        float x=0,y=0,z=.7f,turn=0,tilt=0,opening=0;
        switch(cue){
            case 0: // A profile cuts across the shop window.
                x=Mathf.Lerp(-1.32f,1.26f,t);z=.94f-.18f*Mathf.Sin(Mathf.PI*t);
                turn=-43;tilt=13;opening=17;break;
            case 1: // The fortune teller rises from below the counter.
                y=Mathf.Lerp(-.86f,.028f,attack)-vanish*.9f;z=.69f-.14f*attack;
                turn=13-25*attack;tilt=21-36*attack;opening=31*attack;break;
            case 2: // The photographer leans into the safelight.
                x=.67f*(1-attack)+.09f;z=1.06f-.35f*attack;
                turn=26;tilt=-37*attack;opening=33*attack;break;
            case 3: // A skewed portrait snaps into alignment.
                z=.79f-.34f*attack;tilt=Mathf.Lerp(93,-8,attack);opening=42*attack;
                x=-.13f*(1-attack);turn=-9;break;
            case 4: // The corridor figure rushes up to the lens.
                z=2.2f-1.54f*attack;turn=-13+9*Mathf.Sin(t*10);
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
        var headPose=Quaternion.Euler(-5+Mathf.Sin(t*24)*2,0,tilt);
        PutPivot(skull,origin,headPose);
        Vector3 chin=bird?new Vector3(0,1.90f,.19f):new Vector3(0,-.08f,.1f);
        var jawPose=headPose*Quaternion.Euler(opening,0,0);
        mandible.localRotation=jawPose;
        mandible.localPosition=origin+headPose*(chin-origin)-jawPose*chin;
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
