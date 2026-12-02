using System;
using UnityEngine;

namespace BigPigeon
{
    // Shared 11 -> 24 -> (4 action logits + critic) neural policy.
    // Strong player priorities are explicit orders; the policy resolves mixed priorities.
    [Serializable]
    public class PolicyWeights
    {
        public int observations = 11, hidden = 24, actions = 4, samples;
        public float[] input, output;
        public float validationReward, randomReward, optimalAgreement;
    }

    public sealed class PigeonPolicy
    {
        public const int N = 11, H = 24, A = 4, O = 5;
        public PolicyWeights weights;
        readonly float[] hidden = new float[H], logits = new float[O];
        public bool Ready { get { return weights != null && weights.input != null && weights.input.Length == H * (N + 1); } }
        public PigeonPolicy()
        {
            var asset = Resources.Load<TextAsset>("PigeonPolicy");
            if (asset != null) weights = JsonUtility.FromJson<PolicyWeights>(asset.text);
        }
        public int Decide(float[] observation)
        {
            if (!Ready) throw new InvalidOperationException("PigeonPolicy weights are missing. Run Big Pigeon/Train policy.");
            Forward(weights, observation, hidden, logits);
            int best = 0;
            for (int a = 1; a < A; a++) if (logits[a] > logits[best]) best = a;
            return best;
        }
        // Goal choice is explicitly invariant to the risk slider. Risk acts on execution,
        // exposure and safety in PigeonRisk; it cannot turn a scout into a thief.
        public int DecideIntent(float[] observation)
        {
            if(!Ready)throw new InvalidOperationException("Pigeon policy is missing.");
            int ordered=0;for(int i=1;i<3;i++)if(observation[i]>observation[ordered])ordered=i;
            float second=0;for(int i=0;i<3;i++)if(i!=ordered)second=Mathf.Max(second,observation[i]);
            if(observation[ordered]-second>=.2f)return ordered;
            float[] context=(float[])observation.Clone();
            context[3]=.5f;context[6]=0;context[7]=1;context[8]=0;
            Forward(weights,context,hidden,logits);
            int best=0;for(int a=1;a<3;a++)if(logits[a]>logits[best])best=a;
            return best;
        }
        public static void Forward(PolicyWeights w, float[] x, float[] h, float[] y)
        {
            for (int j = 0; j < H; j++)
            {
                float v = w.input[j * (N + 1) + N];
                for (int i = 0; i < N; i++) v += w.input[j * (N + 1) + i] * (x[i] * 2f - 1f);
                h[j] = (float)Math.Tanh(v);
            }
            for (int k = 0; k < O; k++)
            {
                float v = w.output[k * (H + 1) + H];
                for (int j = 0; j < H; j++) v += w.output[k * (H + 1) + j] * h[j];
                y[k] = v;
            }
        }
        public static void Softmax(float[] y, float[] p)
        {
            float max = y[0], sum = 0;
            for (int a = 1; a < A; a++) max = Mathf.Max(max, y[a]);
            for (int a = 0; a < A; a++) { p[a] = Mathf.Exp(y[a] - max); sum += p[a]; }
            for (int a = 0; a < A; a++) p[a] /= sum;
        }
    }

#if UNITY_EDITOR
    public static class PigeonPPOTrainer
    {
        // PPO on randomized one-step structured decision episodes.
        // Movement, perception and event effects are handled by the game, not trained here.
        const int B = 512, Updates = 240, Epochs = 4;
        class Sample { public float[] x; public int a; public float oldP, reward, advantage; }
        static float U(System.Random r) { return (float)r.NextDouble(); }
        public static float Reward(float[] x, int a)
        {
            float safe = x[6] * (1 - x[3]);
            if (a == 0) return 2.2f*x[0]*(.25f+.75f*x[5])+.5f*x[9]-1.6f*safe-.45f;
            if (a == 1) return 2.2f*x[1]*(.25f+.75f*x[4])+.25f*x[8]-1.8f*safe-.35f;
            if (a == 2) return 1.8f*x[2]*(1-.55f*Mathf.Max(x[4],x[5]))+.4f*x[0]*(1-x[5])-.8f*safe-.3f;
            return 1.5f*(1-x[7])+1.9f*safe+.7f*x[8]-.9f;
        }
        [UnityEditor.MenuItem("Big Pigeon/Train policy (PPO)")]
        public static void TrainAndSave()
        {
            var rng = new System.Random(741);
            var w = new PolicyWeights { input = new float[PigeonPolicy.H*(PigeonPolicy.N+1)], output = new float[PigeonPolicy.O*(PigeonPolicy.H+1)] };
            for(int i=0;i<w.input.Length;i++) w.input[i]=(U(rng)-.5f)*.35f;
            for(int i=0;i<w.output.Length;i++) w.output[i]=(U(rng)-.5f)*.2f;
            var gi=new float[w.input.Length]; var go=new float[w.output.Length];
            var mi=new float[gi.Length]; var vi=new float[gi.Length]; var mo=new float[go.Length]; var vo=new float[go.Length];
            var h=new float[PigeonPolicy.H]; var y=new float[PigeonPolicy.O]; var p=new float[4]; var dy=new float[5]; var dh=new float[PigeonPolicy.H];
            var batch=new Sample[B]; int step=0;
            for(int u=0;u<Updates;u++)
            {
                float mean=0, variance=0;
                for(int n=0;n<B;n++)
                {
                    var s=new Sample {x=new float[11]};
                    for(int i=0;i<11;i++) s.x[i]=U(rng);
                    PigeonPolicy.Forward(w,s.x,h,y); PigeonPolicy.Softmax(y,p);
                    float draw=U(rng); s.a=3;
                    for(int a=0;a<4;a++) { draw-=p[a]; if(draw<=0){s.a=a;break;} }
                    s.oldP=p[s.a]; s.reward=Reward(s.x,s.a); s.advantage=s.reward-y[4];
                    mean+=s.advantage; batch[n]=s;
                }
                mean/=B;
                foreach(var s in batch) variance+=(s.advantage-mean)*(s.advantage-mean);
                float sigma=Mathf.Sqrt(variance/B)+.0001f;
                foreach(var s in batch) s.advantage=(s.advantage-mean)/sigma;
                for(int e=0;e<Epochs;e++)
                {
                    Array.Clear(gi,0,gi.Length); Array.Clear(go,0,go.Length);
                    foreach(var s in batch)
                    {
                        PigeonPolicy.Forward(w,s.x,h,y); PigeonPolicy.Softmax(y,p);
                        float ratio=p[s.a]/Mathf.Max(.00001f,s.oldP);
                        bool clipped=(s.advantage>0 && ratio>1.2f)||(s.advantage<0 && ratio<.8f);
                        float coeff=clipped?0:ratio*s.advantage;
                        float entropy=0;
                        for(int a=0;a<4;a++) entropy-=p[a]*Mathf.Log(Mathf.Max(p[a],.000001f));
                        for(int a=0;a<4;a++) dy[a]=-coeff*((a==s.a?1:0)-p[a])+.012f*p[a]*(Mathf.Log(Mathf.Max(p[a],.000001f))+entropy);
                        dy[4]=.5f*(y[4]-s.reward);
                        Array.Clear(dh,0,dh.Length);
                        for(int k=0;k<5;k++)
                        {
                            for(int j=0;j<PigeonPolicy.H;j++) { go[k*25+j]+=dy[k]*h[j]/B; dh[j]+=dy[k]*w.output[k*25+j]; }
                            go[k*25+24]+=dy[k]/B;
                        }
                        for(int j=0;j<PigeonPolicy.H;j++)
                        {
                            float d=dh[j]*(1-h[j]*h[j])/B;
                            for(int i=0;i<11;i++) gi[j*12+i]+=d*(s.x[i]*2-1);
                            gi[j*12+11]+=d;
                        }
                    }
                    step++; float lr=.0025f*(1-.7f*u/Updates);
                    Adam(w.input,gi,mi,vi,step,lr); Adam(w.output,go,mo,vo,step,lr);
                }
            }
            float score=0,random=0; int matches=0;
            for(int n=0;n<4000;n++)
            {
                var x=new float[11]; for(int i=0;i<11;i++) x[i]=U(rng);
                PigeonPolicy.Forward(w,x,h,y); int pick=0,best=0;
                for(int a=1;a<4;a++) {if(y[a]>y[pick])pick=a;if(Reward(x,a)>Reward(x,best))best=a;}
                score+=Reward(x,pick); random+=Reward(x,rng.Next(4)); if(pick==best)matches++;
            }
            w.samples=Updates*B; w.validationReward=score/4000; w.randomReward=random/4000; w.optimalAgreement=matches/4000f;
            System.IO.Directory.CreateDirectory("Assets/BigPigeon/Resources");
            System.IO.File.WriteAllText("Assets/BigPigeon/Resources/PigeonPolicy.json",JsonUtility.ToJson(w));
            UnityEditor.AssetDatabase.Refresh();
            Debug.Log("PPO TRAINED: "+w.samples+" episodes; held-out reward "+w.validationReward.ToString("F3")+" vs random "+w.randomReward.ToString("F3")+"; optimal agreement "+w.optimalAgreement.ToString("P1"));
        }
        static void Adam(float[] w,float[] g,float[] m,float[] v,int t,float lr)
        {
            float b1=1-Mathf.Pow(.9f,t), b2=1-Mathf.Pow(.999f,t);
            for(int i=0;i<w.Length;i++){float d=Mathf.Clamp(g[i],-1,1);m[i]=.9f*m[i]+.1f*d;v[i]=.999f*v[i]+.001f*d*d;w[i]-=lr*(m[i]/b1)/(Mathf.Sqrt(v[i]/b2)+1e-8f);}
        }
    }
#endif
}


