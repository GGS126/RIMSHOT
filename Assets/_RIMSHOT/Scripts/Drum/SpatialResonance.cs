using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rimshot
{
    public sealed class SpatialResonance : MonoBehaviour
    {
        [SerializeField, Range(0f,1f)] private float intensity=.65f;
        [SerializeField, Range(.2f,1.2f)] private float maximumRadius=.95f;
        private sealed class Wave
        {
            public MeshRenderer Renderer; public Transform Transform;
            public double Start, HitDsp; public float Life, Radius, Amount;
            public DrumType Instrument; public Color Color; public bool Active; public int Priority;
        }
        private readonly Wave[] waves=new Wave[16];
        private readonly MeshRenderer[] preparation=new MeshRenderer[2];
        private readonly LineRenderer[] trails=new LineRenderer[2];
        private readonly DrumStick[] sticks=new DrumStick[2];
        private readonly double[] trailUntil=new double[2];
        private readonly int[] lastSlot=new int[8];
        private readonly double[] lastHit=new double[8];
        private StageScore score; private MusicManager music; private StadiumShow stadium;
        private LiftGesture lift; private DrumPad[] pads;
        private Transform visualRoot;
        private Mesh ring; private Material material; private MaterialPropertyBlock properties;
        private int cursor,seenLiftPairs,rollStreak; private double lastRoll;
        private bool connected;
        private static readonly int Tint=Shader.PropertyToID("_Tint");
        public int ActiveWaves {get;private set;}
        public int Emissions {get;private set;}
        public float LastAmount {get;private set;}
        public bool Ready => ring!=null&&material!=null;
        private float Amount=>intensity*PlayerSettings.Get(PlayerSettings.Option.Impact)*PlayerSettings.Get(PlayerSettings.Option.Stage);

        public void Initialize(StageScore owner,MusicManager transport)
        {
            if(score!=null)return;
            score=owner;music=transport;lift=GetComponent<LiftGesture>();
            stadium=FindFirstObjectByType<StadiumShow>();pads=FindObjectsByType<DrumPad>(FindObjectsSortMode.None);
            foreach(var stick in FindObjectsByType<DrumStick>(FindObjectsSortMode.None))
                if(stick.Hand!=DrumHand.None)sticks[stick.Hand==DrumHand.Left?0:1]=stick;
            var shader=Resources.Load<Shader>("RimshotSpatialWave");
            if(shader==null)return;
            material=new Material(shader){name="RIMSHOT Spatial Wave Shared",enableInstancing=true};
            visualRoot=new GameObject("Spatial Resonance World").transform;
            properties=new MaterialPropertyBlock();ring=BuildRing();
            for(int i=0;i<waves.Length;i++)waves[i]=new Wave{Renderer=CreateRing("Resonance Wave "+i)};
            for(int i=0;i<2;i++)
            {
                preparation[i]=CreateRing("Lift Preparation "+i);
                var go=new GameObject("Resonance Trail "+i);go.transform.SetParent(visualRoot,false);
                var line=go.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=true;
                line.positionCount=8;line.startWidth=.009f;line.endWidth=.001f;line.shadowCastingMode=ShadowCastingMode.Off;
                line.receiveShadows=false;line.enabled=false;trails[i]=line;
            }
            for(int i=0;i<waves.Length;i++)waves[i].Transform=waves[i].Renderer.transform;
            Clear();Connect();
        }
        private void OnEnable(){if(Ready)Connect();}
        private void Connect()
        {
            if(connected||score==null)return;connected=true;
            foreach(var pad in pads)pad.Hit+=OnHit;
            score.NotePerformed+=OnNote;score.Reset+=Clear;music.Ended+=OnEnd;
        }
        private void OnDisable()
        {
            if(connected){foreach(var pad in pads)if(pad!=null)pad.Hit-=OnHit;
                score.NotePerformed-=OnNote;score.Reset-=Clear;music.Ended-=OnEnd;connected=false;}
            Clear();
        }
        private void OnDestroy(){if(visualRoot!=null)Destroy(visualRoot.gameObject);if(material!=null)Destroy(material);if(ring!=null)Destroy(ring);}
        private void OnEnd(SongEndReason reason)=>Clear();
        public void Clear()
        {
            foreach(var wave in waves)if(wave!=null){wave.Active=false;if(wave.Renderer!=null)wave.Renderer.enabled=false;}
            foreach(var renderer in preparation)if(renderer!=null)renderer.enabled=false;
            foreach(var trail in trails)if(trail!=null)trail.enabled=false;
            Array.Fill(lastSlot,-1);Array.Fill(lastHit,double.NegativeInfinity);Array.Clear(trailUntil,0,2);
            cursor=seenLiftPairs=rollStreak=0;lastRoll=double.NegativeInfinity;
            ActiveWaves=Emissions=0;LastAmount=0;
        }
        private MeshRenderer CreateRing(string name)
        {
            var go=new GameObject(name);go.transform.SetParent(visualRoot,false);
            go.AddComponent<MeshFilter>().sharedMesh=ring;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.enabled=false;return renderer;
        }
        private static Mesh BuildRing()
        {
            const int N=32;var v=new Vector3[N*3];var c=new Color[v.Length];var indices=new int[N*12];
            for(int i=0;i<N;i++)for(int b=0;b<3;b++)
            {float a=i*Mathf.PI*2/N;float r=.9f+.05f*b;v[i*3+b]=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);c[i*3+b]=new Color(1,1,1,b==1?1:0);}
            int at=0;for(int i=0;i<N;i++)for(int b=0;b<2;b++)
            {int a=i*3+b,d=((i+1)%N)*3+b;indices[at++]=a;indices[at++]=d;indices[at++]=a+1;indices[at++]=a+1;indices[at++]=d;indices[at++]=d+1;}
            var mesh=new Mesh{name="Spatial Annulus 32"};mesh.vertices=v;mesh.colors=c;mesh.triangles=indices;mesh.RecalculateBounds();return mesh;
        }
        private bool CanEmit=>Ready&&music.RhythmOnly&&music.State==MusicState.Playing&&!StageMenuPanels.PerformancePaused&&Amount>0;
        private void OnHit(DrumHit hit){if(CanEmit)Emit(hit,NoteTechnique.Normal,false);}
        private void OnNote(DrumHit hit,NoteTechnique technique,bool success)
        {
            if(!CanEmit)return;
            Emit(hit,technique,success);
            float accent=technique==NoteTechnique.Soft?.06f:success?technique==NoteTechnique.Lift?.9f:.65f:.15f;
            if(technique==NoteTechnique.Roll)
            {
                rollStreak=music.Position-lastRoll<.4d?Mathf.Min(8,rollStreak+1):1;lastRoll=music.Position;
                accent=.18f+rollStreak*.045f;
            }
            stadium?.AccentPerformance(accent*Amount);
            if(success&&hit.Hand!=DrumHand.None&&technique is NoteTechnique.Power or NoteTechnique.Lift or NoteTechnique.Roll)
            {int hand=hit.Hand==DrumHand.Left?0:1;trailUntil[hand]=music.Position+.16d;
                if(sticks[hand]!=null){var point=sticks[hand].TipPosition;for(int i=0;i<8;i++)trails[hand].SetPosition(i,point);}}
            if(score.LiftPairs>seenLiftPairs)
            {
                seenLiftPairs=score.LiftPairs;
                var center=hit.Position;if(sticks[0]!=null&&sticks[1]!=null)center=(sticks[0].TipPosition+sticks[1].TipPosition)*.5f;
                center.y=.035f;Spawn(center,Vector3.up,Color.Lerp(DrumPresentation.ColorFor(DrumType.LeftCrash),DrumPresentation.ColorFor(DrumType.Crash),.5f),.95f,.75f,1f,DrumType.Unassigned,hit.DspTime);
            }
        }
        private void Emit(DrumHit hit,NoteTechnique kind,bool success)
        {
            int instrument=(int)hit.Instrument;if(instrument<=0||instrument>=lastSlot.Length)return;
            float size=hit.Instrument switch{DrumType.HiHat=>.16f,DrumType.Kick=>.65f,DrumType.Crash or DrumType.LeftCrash=>.45f,_=>.30f};
            float life=.28f;float amount=.12f+.18f*hit.Strength;
            if(kind==NoteTechnique.Soft){size*=.62f;amount*=.55f;}
            if(success&&kind is NoteTechnique.Power or NoteTechnique.Lift){size*=1.65f;amount=.65f;life=.48f;}
            if(kind==NoteTechnique.Roll){size*=1f+rollStreak*.025f;amount=.2f+.025f*rollStreak;}
            int priority=kind==NoteTechnique.Normal?0:success?2:1;
            int prior=lastSlot[instrument];
            if(prior>=0&&lastHit[instrument]==hit.DspTime&&waves[prior].Active&&waves[prior].HitDsp==hit.DspTime&&waves[prior].Instrument==hit.Instrument)
            {var wave=waves[prior];if(priority>wave.Priority){wave.Amount=amount;wave.Radius=Mathf.Min(maximumRadius,size);wave.Life=life;wave.Priority=priority;}return;}
            if(hit.DspTime-lastHit[instrument]<.025d)return;
            var position=hit.Position;var normal=hit.Pad!=null?hit.Pad.transform.up:Vector3.up;
            if(hit.Instrument==DrumType.Kick){position.y=.035f;normal=Vector3.up;}else position+=normal*.016f;
            lastSlot[instrument]=Spawn(position,normal,DrumPresentation.ColorFor(hit.Instrument),size,life,amount,hit.Instrument,hit.DspTime);lastHit[instrument]=hit.DspTime;waves[lastSlot[instrument]].Priority=priority;
        }
        private int Spawn(Vector3 position,Vector3 normal,Color color,float radius,float life,float amount,DrumType instrument,double dsp)
        {
            int index=cursor++%waves.Length;var wave=waves[index];wave.Active=true;wave.Start=music.Position;
            wave.Life=life;wave.Radius=Mathf.Min(maximumRadius,radius);wave.Amount=amount;wave.Color=color;
            wave.Priority=0;wave.Instrument=instrument;wave.HitDsp=dsp;wave.Transform.SetPositionAndRotation(position,Quaternion.FromToRotation(Vector3.up,normal));
            Emissions++;LastAmount=amount;return index;
        }
        private void LateUpdate()
        {
            if(!Ready)return;
            if(music.State==MusicState.Ended||music.State==MusicState.Idle){Clear();return;}
            float gain=Amount;ActiveWaves=0;
            foreach(var wave in waves)
            {
                if(!wave.Active)continue;float age=(float)(music.Position-wave.Start)/wave.Life;
                if(age>=1f||age<0){wave.Active=false;if(wave.Renderer!=null)wave.Renderer.enabled=false;continue;}
                float radius=Mathf.Lerp(.035f,wave.Radius,Mathf.SmoothStep(0,1,age));wave.Transform.localScale=Vector3.one*radius;
                var tint=wave.Color;tint.a=wave.Amount*gain*(1-age)*(1-age);properties.SetColor(Tint,tint);wave.Renderer.SetPropertyBlock(properties);
                wave.Renderer.enabled=gain>0;if(wave.Renderer.enabled)ActiveWaves++;
            }
            bool paused=music.State!=MusicState.Playing||StageMenuPanels.PerformancePaused;
            for(int hand=0;hand<2;hand++)
            {
                bool ready=lift!=null&&lift.Progress>0&&sticks[hand]!=null&&gain>0&&music.State!=MusicState.Ended;
                preparation[hand].enabled=ready;
                if(ready&&!paused){preparation[hand].transform.position=sticks[hand].TipPosition;preparation[hand].transform.localScale=Vector3.one*(.035f+.025f*lift.Progress);
                    properties.SetColor(Tint,new Color(.72f,.5f,1f,(.12f+.18f*lift.Progress)*gain));preparation[hand].SetPropertyBlock(properties);}
                bool trail=sticks[hand]!=null&&music.Position<trailUntil[hand]&&gain>0;trails[hand].enabled=trail;
                if(trail){trails[hand].startColor=new Color(.55f,.85f,1f,.4f*gain);trails[hand].endColor=Color.clear;
                    if(!paused){for(int i=7;i>0;i--)trails[hand].SetPosition(i,trails[hand].GetPosition(i-1));trails[hand].SetPosition(0,sticks[hand].TipPosition);}}
            }
        }
    }
}
