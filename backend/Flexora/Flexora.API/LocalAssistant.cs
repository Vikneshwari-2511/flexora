using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System.Text.RegularExpressions;

namespace Flexora.API;

// MiniLM retrieves a supported FAQ intent. Answers are rendered from the current public page.
public sealed class LocalAssistant : IDisposable
{
    private readonly Dictionary<string,int> tokens = new();
    private readonly InferenceSession? model;
    private readonly Dictionary<string,float[]> examples=new();
    private static readonly Dictionary<string,string[]> Topics=new()
    {
        ["pricing"]=["How much does it cost per month?","What plans can I buy?"],
        ["export"]=["Can I download my customer data?","How do I get a copy of my records?"],
        ["cancel"]=["How do I stop my subscription?","I want to leave the platform"],
        ["find"]=["Where can I discover nearby shops?","Browse local businesses"],
        ["start"]=["How do I launch my own website?","I want to get my shop online"],
        ["hours"]=["When do you close today?","Are you open on Sundays?","What are your working hours?"],
        ["contact"]=["How can I reach you?","What is your address and phone number?"],
        ["prices"]=["How much are your products?","Show me your menu and services"],
        ["enquiry"]=["How do I make a reservation?","Can I place an order or book an appointment?"]
    };
    public LocalAssistant()
    {
        var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AGAM","Flexora","assistant");
        if(!File.Exists(Path.Combine(dir,"model.onnx"))||!File.Exists(Path.Combine(dir,"vocab.txt")))return;
        foreach(var token in File.ReadLines(Path.Combine(dir,"vocab.txt")))tokens[token]=tokens.Count;
        using var options=new Microsoft.ML.OnnxRuntime.SessionOptions{IntraOpNumThreads=2,InterOpNumThreads=1};
        model=new InferenceSession(Path.Combine(dir,"model.onnx"),options);
        foreach(var pair in Topics)foreach(var text in pair.Value)examples[text]=Encode(text);
    }
    private float[] Encode(string text)
    {
        var ids=new List<long>{101};
        foreach(Match m in Regex.Matches(text.ToLowerInvariant(),@"[a-z0-9]+|[^\s]"))
        {
            int start=0;
            while(start<m.Length && ids.Count<63)
            {
                int end=m.Length,index=100;
                for(;end>start;end--)
                    if(tokens.TryGetValue((start>0?"##":"")+m.Value[start..end],out index))break;
                ids.Add(end==start?100:index);
                if(end==start)break;
                start=end;
            }
            if(ids.Count>=63)break;
        }
        ids.Add(102);
        NamedOnnxValue Input(string name,long[] values)=>NamedOnnxValue.CreateFromTensor(name,
            new DenseTensor<long>(values,new[]{1,ids.Count}));
        using var result=model!.Run(new[]{Input("input_ids",ids.ToArray()),Input("attention_mask",ids.Select(_=>1L).ToArray()),Input("token_type_ids",new long[ids.Count])});
        var tensor=result.First().AsTensor<float>();
        var pooled=new float[tensor.Dimensions[2]];
        for(int i=0;i<ids.Count;i++)for(int j=0;j<pooled.Length;j++)pooled[j]+=tensor[0,i,j];
        var norm=MathF.Sqrt(pooled.Sum(v=>v*v));
        return pooled.Select(v=>v/norm).ToArray();
    }
    public string? Match(string question,bool shop)
    {
        if(model==null)return null;
        var vector=Encode(question);
        double best=.36;
        string? intent=null;
        foreach(var (topic,values) in Topics)
        {
            if(shop!=(topic is "hours" or "contact" or "prices" or "enquiry"))continue;
            foreach(var text in values)
            {
                var score=vector.Zip(examples[text],(x,y)=>x*y).Sum();
                if(score>best){intent=topic;best=score;}
            }
        }
        return intent;
    }
    public void Dispose()=>model?.Dispose();
}
