using UnityEngine;

[DefaultExecutionOrder(240)] public sealed class Actor703 : MonoBehaviour
{
    SpriteRenderer source,visual; Animator view; EnemyController enemy; Transform target; Rigidbody2D body;
    string state; bool facesRight,originalFacingLeft; float talkingUntil,lastX;
    public SpriteRenderer Visible=>visual;
    public static void Attach(Transform actor,SpriteRenderer renderer,string family,EnemyController enemy=null,Transform target=null,bool originalFacingLeft=true)
    {
        if(!actor||!renderer||actor.GetComponent<Actor703>()||!LastRailCampaign.IsExpeditionScene(actor.gameObject.scene.name))return;
        var controller=Resources.Load<RuntimeAnimatorController>("Actors703/"+family);if(!controller)return;
        var a=actor.gameObject.AddComponent<Actor703>();a.source=renderer;a.enemy=enemy;a.target=target;a.originalFacingLeft=originalFacingLeft;
        a.body=actor.GetComponent<Rigidbody2D>();a.lastX=actor.position.x;
        var wrapper=actor.GetComponent<V7ActorArt>();if(enemy && wrapper)wrapper.enabled=false;
        var original=renderer.GetComponent<Animator>();if(original)original.enabled=false;
        var child=new GameObject("V703 · "+family);child.transform.SetParent(renderer.transform,false);
        var sr=a.visual=child.AddComponent<SpriteRenderer>();sr.sharedMaterial=renderer.sharedMaterial;sr.sortingLayerID=renderer.sortingLayerID;sr.sortingOrder=renderer.sortingOrder;sr.color=renderer.color;
        var bounds=renderer.bounds;var col=actor.GetComponent<Collider2D>();float height=enemy&&col?col.bounds.size.y:Mathf.Clamp(bounds.size.y,1.05f,1.65f);
        if(enemy && wrapper && wrapper.idle)height=wrapper.height;
        float floor=enemy&&col?col.bounds.min.y:renderer.transform.position.y+(renderer.sprite?renderer.sprite.bounds.min.y*renderer.transform.lossyScale.y:0f);
        child.transform.position=new Vector3(renderer.transform.position.x,floor,renderer.transform.position.z);
        child.transform.localScale=new Vector3(height/Mathf.Max(.001f,Mathf.Abs(renderer.transform.lossyScale.x)),height/Mathf.Max(.001f,Mathf.Abs(renderer.transform.lossyScale.y)),1);
        a.facesRight=family.StartsWith("infectado")||family=="crow_sniper"||family=="spore_enemy";
        a.view=child.AddComponent<Animator>();a.view.runtimeAnimatorController=controller;a.view.applyRootMotion=false;a.view.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Set("Idle");a.view.Update(0);renderer.forceRenderingOff=true;
    }
    public static void Talk(Transform actor){var a=actor?actor.GetComponent<Actor703>():null;if(a)a.talkingUntil=Time.time+.85f;}
    void Set(string next){if(state==next)return;state=next;view.Play("Base Layer."+next,0,0);}
    void LateUpdate(){if(!view)return;string next="Idle";if(enemy){var s=enemy.Current;bool moving=Mathf.Abs(transform.position.x-lastX)>.0001f || (body&&Mathf.Abs(body.linearVelocity.x)>.08f);
        next=s switch{EnemyController.Behavior.Dead=>"Death",EnemyController.Behavior.Hurt=>"Hurt",EnemyController.Behavior.Telegraph=>"Prepare",EnemyController.Behavior.Recover=>enemy.LastStrikeConnected?"Contact":"Idle",EnemyController.Behavior.Chase when moving=>"Chase",EnemyController.Behavior.Patrol when moving=>"Walk",_=>"Idle"};
        bool lookingRight=originalFacingLeft?source.flipX:!source.flipX;visual.flipX=lookingRight!=facesRight;
    }else{if(Time.time<talkingUntil)next="Talk";if(target)visual.flipX=target.position.x>transform.position.x;}
        lastX=transform.position.x;Set(next);source.forceRenderingOff=true;}
    void OnDisable(){if(source)source.forceRenderingOff=false;if(visual)visual.enabled=false;}void OnEnable(){if(visual)visual.enabled=true;}
}
