using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

partial class Cape {
    readonly TaskbarGlass glass=new TaskbarGlass();
    readonly string glassPrefs=Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData),"CapeDusk","taskbar.txt");
    readonly DispatcherTimer changeTimer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(105)};
    bool wantsGlass=false;
    void StartTransparency(){
        try{
            if(File.Exists(glassPrefs)){
                var lines=File.ReadAllLines(glassPrefs);
                if(lines.Length>=2){
                    bool value;int amount;
                    if(bool.TryParse(lines[0],out value))wantsGlass=value;
                    if(int.TryParse(lines[1],out amount)&&new[]{20,35,55}.Contains(amount))glass.Strength=amount;
                }
            }
        }catch{}
        changeTimer.Tick+=RefreshGlass;
        if(wantsGlass){glass.Enable();changeTimer.Start();}
    }
    int retry;
    void RefreshGlass(object sender,EventArgs e){
        if(!glass.Enabled&&wantsGlass&&retry--<=0){retry=18;glass.Enable();}
        glass.Update();
    }
    void StopTransparency(){
        changeTimer.Stop();
        changeTimer.Tick-=RefreshGlass;
        glass.Dispose();
    }
    void ChangeGlass(bool on,int value){
        int previous=glass.Strength;
        glass.Strength=value;
        if(on){
            if(!glass.Enable()){
                glass.Strength=previous;
                MessageBox.Show("暂时无法调节 Windows 任务栏。请等任务栏出现后再试。",title);
                return;
            }
            glass.Update();changeTimer.Start();
        }else{
            changeTimer.Stop();glass.Dispose();
        }
        wantsGlass=on;
        if(test)return;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(glassPrefs));
            File.WriteAllLines(glassPrefs,new[]{on.ToString(),glass.Strength.ToString()});
        }catch{MessageBox.Show("本次设置已生效，但无法保存到下次启动。",title);}
    }
    void TransparencyOptions(){
        Option("开启任务栏透明",()=>ChangeGlass(!wantsGlass,glass.Strength),wantsGlass);
        var group=new MenuItem{Header="任务栏透明度",Padding=new Thickness(9,6,14,6),ToolTip="移入任务栏时恢复原有清晰度。选择档位会开启透明。"};
        foreach(int n in new[]{20,35,55}){
            int amount=n;
            var choice=new MenuItem{Header=n.ToString()+"%",IsChecked=n==glass.Strength,Padding=new Thickness(7,5,14,5)};
            choice.Click+=delegate{ChangeGlass(true,amount);};
            group.Items.Add(choice);
        }
        menu.Items.Add(group);
    }
}
