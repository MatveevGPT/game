using UnityEngine;

public abstract partial class DarkroomRuntime {
    enum Encounter { Quiet, Watching, Retreating, Crossing, Leaving }
    Encounter encounter;
    bool watched,crossed,departed;
    float gaze,wait,rest,pace,armedAt,exitAt,leanIn,noticeDelay,crossingDelay;
    AudioSource distant;
    Vector3 passStart,passEnd;

    bool Visible(Vector3 point,float angle){
        var delta=point-eye.transform.position;
        var viewport=eye.WorldToViewportPoint(point);
        return viewport.z>.1f && viewport.x>.025f && viewport.x<.975f &&
            viewport.y>.025f && viewport.y<.975f &&
            Vector3.Dot(delta.normalized,eye.transform.forward)>Mathf.Cos(angle*Mathf.Deg2Rad)
            && !Physics.Linecast(eye.transform.position,point,1,QueryTriggerInteraction.Ignore);
    }

    void DistantStep(){
        distant.transform.position=person.transform.position;
        distant.pitch=.82f+Random.value*.09f;
        distant.PlayOneShot(clips["steps"],scareVolume*.8f);
    }
    void HideVisitor(){
        person.SetActive(false);encounter=Encounter.Quiet;
        rest=Random.Range(5f,9f);wait=gaze=pace=0;
    }
    // The imported joints pivot in model space. Track the skull, not the FBX origin.
    Transform visitorModel;
    Vector3 VisitorHead => visitorModel.TransformPoint(new Vector3(0,1.986f,.15f));
    void Pose(float lean,float stride,float glance){
        var rotation=Quaternion.Euler(0,180,lean*.48f);
        var hip=Vector3.up*.79f;
        visitorModel.SetLocalPositionAndRotation((hip-rotation*hip)*visitorModel.localScale.x,rotation);
        hallRig.Animate(Quaternion.Euler(4,glance,-lean*.27f),3,glance*.4f,stride,0,stride,pace*13);
    }
    void SetVisitor(Vector3 at,float turn,float lean=0,float stride=0,float glance=0){
        person.transform.SetPositionAndRotation(at,Quaternion.Euler(0,turn,0));
        Pose(lean,stride,glance);
        person.SetActive(true);
    }
    void AdvanceVisitor(float dt){
        if(printing||inspect||phase==7)return;
        var p=body.transform.position;
        rest-=dt;
        if(phase==6){
            // Walk out of the lit bay, always away from the player, behind a real return wall.
            if(!departed && encounter==Encounter.Quiet && p.x<0 && p.z>exitAt){
                encounter=Encounter.Leaving;pace=0;
            }
            if(encounter==Encounter.Leaving){
                pace+=dt;
                float t=Mathf.Clamp01(pace/1.26f);
                float slide=Mathf.SmoothStep(0,1,t);
                SetVisitor(new(-2+1.57f*slide,0,8.06f+slide*.22f),
                    -88*Mathf.Min(t*3,1),0,.63f*Mathf.Sin(t*10),48*slide);
                if(t>=1){departed=true;HideVisitor();}
            }
            if(departed && p.x<0 && p.z>6.36f){phase=7;Lock(false);}
            return;
        }
        // Never summon something into view. Wait for a turn away from the doorway.
        if(!watched && (phase==1||phase==2) && p.z<.7f && elapsed>armedAt
           && !Visible(new(1.48f,1.58f,3.02f),65)){
            watched=true;encounter=Encounter.Watching;pace=wait=gaze=0;
        }
        if(encounter==Encounter.Watching||encounter==Encounter.Retreating){
            pace+=dt;
            if(encounter==Encounter.Watching){
                leanIn=Mathf.SmoothStep(0,1,pace/.78f);
                bool inSight=Visible(VisitorHead,23);
                gaze=inSight?gaze+dt:0;
                if(gaze>noticeDelay||pace>12||p.z>1.45f||phase>2){
                    encounter=Encounter.Retreating;pace=0;
                }
            }
            float back=encounter==Encounter.Retreating?Mathf.SmoothStep(0,1,pace/.41f):0;
            float amount=leanIn*(1-back);
            SetVisitor(new(.39f+.425f*amount,0,3.49f+.18f*back),12,33*amount,0,9);
            if(back>=1)HideVisitor();
            return;
        }
        if(phase!=4)return;
        if(!crossed && rest<=0 && p.z>3.32f){
            // A lateral path in the shop, hidden at both ends by the jambs.
            wait+=dt;
            if(wait>crossingDelay && Visible(new(1.49f,1.48f,2.95f),51)){
                crossed=true;encounter=Encounter.Crossing;pace=0;
                passStart=new(2.89f,0,1.44f);
                passEnd=new(-.58f,0,2.48f);
                if(p.x<1.46f) (passStart,passEnd)=(passEnd,passStart);
            }
        }
        if(encounter==Encounter.Crossing){
            float before=pace;pace+=dt;
            float t=Mathf.Min(1,pace/.94f);
            float beat=4*Mathf.PI*t;
            var at=Vector3.Lerp(passStart,passEnd,t);
            at.z-=.49f*Mathf.Sin(t*Mathf.PI);
            // Lower the hips at full stride so the leading heel meets the floor.
            at.y=-.068f*Mathf.Pow(Mathf.Sin(beat),2);
            float turn=passStart.x>passEnd.x?90:-90;
            SetVisitor(at,turn-17+24*Mathf.Cos(Mathf.PI*t),0,Mathf.Sin(beat));
            if(before<.94f && (int)(before/.235f)!=(int)(pace/.235f))DistantStep();
            // If followed through the doorway, let the figure linger until occluded.
            if(t>=1){
                Pose(0,0,-turn*.62f);
                if(!Visible(VisitorHead,76) && !Visible(person.transform.position+Vector3.up,76))HideVisitor();
            }
        }
    }
}
