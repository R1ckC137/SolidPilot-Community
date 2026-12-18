using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using Map=System.Collections.Generic.Dictionary<string,object>;

// Only high-level events, the public task plan, and public messages belong in this view.
// Never inspect tool output, command strings, agent internals or raw transport messages for UI copy.
internal sealed class WorkTrail {
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly List<string> steps=new List<string>();
    string last="", latestNote="";
    public void Finish(string result){Record(result);watch.Stop();}
    public string Current {get; private set;}
    public string Text {get {return String.Join("\r\n",steps);}}
    public string Elapsed {get {return Stamp(watch.Elapsed);}}
    static string Stamp(TimeSpan t){return ((int)t.TotalMinutes).ToString()+":"+t.Seconds.ToString("00");}
    public static string Short(string str,int max=132) {
        string s=Regex.Replace((str??"").Trim(),@"\s+"," ").Replace("**","").Replace("\u0060","");
        if(s.Length>max){int n=max-1; if(n>0 && Char.IsHighSurrogate(s[n-1]))n--; s=s.Substring(0,n).TrimEnd()+"…";}
        return s;
    }
    public void Record(string title){
        title=Short(title,170);
        if(title.Length==0)return;
        Current=title;
        if(title==last)return;
        last=title;Add(title);
    }
    public void Note(string s) {
        s=Short(s,520); if(s.Length==0||s==latestNote)return;
        latestNote=s;Add(s);
    }
    void Add(string s) {
        if(steps.Count>=60)steps.RemoveAt(0);
        steps.Add(Elapsed+"    "+s);
    }
    static string Get(Map obj,string field){return CodexClient.Get(obj,field);}
    static IEnumerable<Map> Rows(Map obj,string field){
        object value;
        var data=obj!=null&&obj.TryGetValue(field,out value)?value as System.Collections.IEnumerable:null;
        return data==null?Enumerable.Empty<Map>():data.OfType<Map>();
    }
    static string TaskName(string name){
        switch(name){
            case "get_selection":return "Читаю виділення в SOLIDWORKS";
            case "verify_state":return "Перевіряю стан моделі";
            case "analyze_assembly":return "Перевіряю склад збірки";
            case "analyze_model":return "Переглядаю дерево побудови";
            case "add_mate":return "Додаю спряження";
            case "modify_dimension":return "Змінюю розмір";
            case "web_search":case "search":return "Шукаю дані";
            case "view_image":return "Переглядаю зображення";
            case "apply_patch":return "Вношу правки у файли";
            case "exec_command":return "Запускаю команду";
            case "write_stdin":return "Перевіряю виконання команди";
            default:return "";
        }
    }
    public static string ActionLabel(string method,Map p, Map item) {
        if(method=="item/autoApprovalReview/started")return "Автоматично перевіряю команду";
        if(method=="item/autoApprovalReview/completed"){
            switch(Get(CodexClient.Child(p,"review"),"status")){
                case "approved":return "Команда пройшла перевірку";
                case "denied":return "Перевірка заблокувала команду";
                case "timedOut":return "Час перевірки команди вичерпано";
                case "aborted":return "Перевірку зупинено";
            }
        }
        if(method=="turn/plan/updated"){
            var steps=Rows(p,"plan").ToList();
            int i=steps.FindIndex(x=>Get(x,"status")=="inProgress");
            if(i>=0)return "Крок "+(i+1)+" з "+steps.Count+"  ·  "+Short(Get(steps[i],"step"));
            return "";
        }
        bool end=method=="item/completed";
        if(!end&&method!="item/started")return "";
        string type=Get(item,"type"),state=Get(item,"status"),name="";
        switch(type){
            case "commandExecution":
                if(end){
                    if(state=="declined" || state=="cancelled")return "Команду не виконано";
                    if(state=="failed"|| (Get(item,"exitCode")!=""&&Get(item,"exitCode")!="0"))return "Команда завершилася з помилкою";
                    return "Команда завершилася";
                }
                var a=Rows(item,"commandActions").FirstOrDefault();
                switch(Get(a,"type")){
                    case "read":return "Читаю файл";
                    case "search":return "Шукаю вміст у файлах";
                    case "listFiles":return "Переглядаю файли проєкту";
                    default:return "Запускаю команду";
                }
            case "webSearch":return end?"Пошук завершився":"Шукаю джерела в інтернеті";
            case "fileChange":
                if(!end)return "Вношу правки у файли";
                return state=="completed"?"Файли оновлено":"Не всі правки застосовано";
            case "dynamicToolCall":case "mcpToolCall":
                if(end)return state=="failed" || Get(item,"success")=="False"?"Інструмент повернув помилку":"Отримав результат інструмента";
                name=TaskName(Get(item,"tool"));
                return name!=""?name:(Get(item,"server")=="SolidPilot"?"Працюю з моделлю в SolidPilot":"Викликаю інструмент");
            case "imageView":return end?"Переглянув зображення":"Переглядаю зображення";
            case "imageGeneration":return end?"Генерація завершилась":"Створюю зображення";
            case "contextCompaction":return end?"Контекст оновлено":"Скорочую довгу історію діалогу";
            case "plan":return end?"План готовий":"Складаю план роботи";
            default:return "";
        }
    }
}


