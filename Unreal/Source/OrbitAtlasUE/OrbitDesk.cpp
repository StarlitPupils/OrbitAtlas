#include "OrbitDesk.h"
#include "Widgets/Layout/SConstraintCanvas.h"
#include "Serialization/JsonSerializer.h"
#include "Misc/FileHelper.h"
#include "ImageUtils.h"
#include "Widgets/Layout/SBox.h"
#include "Widgets/Layout/SScaleBox.h"
#include "Widgets/Layout/SScrollBox.h"
#include "Engine/Engine.h"
#include "Engine/GameViewportClient.h"
#include "Widgets/SWindow.h"
#include "Framework/Application/SlateApplication.h"

using namespace Atlas;

void SOrbitDesk::Construct(const FArguments& args){
    Directory=args._Directory;
    if(Directory.IsEmpty()||!FPaths::FileExists(Directory/TEXT("atlas.json")))Directory.Reset();
    else Data=Read(TEXT("atlas.json"));
    if(Data){Revision=Num(Data,TEXT("rev"));Play=Data->GetBoolField(TEXT("motion"));}
    SetCanTick(true);
    InitializeStudio();
    ChildSlot[SNew(SConstraintCanvas)
        +SConstraintCanvas::Slot().Anchors(FAnchors(0,0)).Alignment(FVector2D(0,0))
        .Offset_Lambda([this]{
            Layout L(GetCachedGeometry());P A=L.ToLocal(P(310,191));
            return FMargin(A.X,A.Y,1136*L.S,(Graph?ToolbarHeight:681.f)*L.S);
        })[Scale.ToSharedRef()]
        +SConstraintCanvas::Slot().Anchors(FAnchors(0,0)).Alignment(FVector2D(0,0))
        .Offset_Lambda([this]{
            Atlas::Layout L(GetCachedGeometry());
            const bool Ask=Tab==2;
            P A=L.ToLocal(Ask?P(326,219):P(1024,545));
            return FMargin(A.X,A.Y,(Ask?918:230)*L.S,48*L.S);
        })[
            SNew(SScaleBox).Stretch(EStretch::ScaleToFit)
            [SNew(SBox).WidthOverride_Lambda([this]{return FOptionalSize(Tab==2?918.f:230.f);}).HeightOverride(48)
            [SAssignNew(Input,SEditableTextBox).Style(&TextField)
            .Font(Typeface(17))
            .Padding(FMargin(12,6))
            .BackgroundColor(FLinearColor::White)
            .ForegroundColor(FLinearColor::White)
            .FocusedForegroundColor(FLinearColor::White)
            .OnTextCommitted_Lambda([this](const FText&,ETextCommit::Type How){if(How==ETextCommit::OnEnter)Submit();})]]
        ]
    ];
    ApplySettings();UpdateInput();
}
SOrbitDesk::Obj SOrbitDesk::Read(const FString& name)const{
    FString content;Obj result;
    if(!Directory.IsEmpty()&&FFileHelper::LoadFileToString(content,*(Directory/name))){
        auto reader=TJsonReaderFactory<>::Create(content);
        if(FJsonSerializer::Deserialize(reader,result))return result;
    }
    return {};
}
FString SOrbitDesk::Str(const Obj& o,const TCHAR* field){
    FString s;if(o)o->TryGetStringField(field,s);return s;
}
double SOrbitDesk::Num(const Obj& o,const TCHAR* field){
    double n=0;if(o)o->TryGetNumberField(field,n);return n;
}
int SOrbitDesk::Count(const Obj& o,const TCHAR* key){
    const TArray<TSharedPtr<FJsonValue>>* values=nullptr;
    return o&&o->TryGetArrayField(key,values)?values->Num():0;
}
SOrbitDesk::Obj SOrbitDesk::Item(const Obj& o,const TCHAR* key,int index){
    if(index<0||index>=Count(o,key))return {};
    return o->GetArrayField(key)[index]->AsObject();
}
SOrbitDesk::Obj SOrbitDesk::Profile()const{return Item(Data,TEXT("subjects"),Subject);}
SOrbitDesk::Obj SOrbitDesk::Focus()const{
    if(Tab==2&&Answer)return Item(Answer,TEXT("items"),Pick);
    if(Tab==0&&Axis>=0){
        const auto area=Item(Profile(),TEXT("areas"),Axis);
        const TSharedPtr<FJsonObject>* obj=nullptr;
        if(area&&area->TryGetObjectField(TEXT("pick"),obj))return *obj;
        return {};
    }
    return Item(Profile(),TEXT("picks"),Pick);
}
void SOrbitDesk::Show(const FString& msg){Notice=msg;NoticeTTL=3.8f;}
void SOrbitDesk::Send(const FString& action,const FString& id,const FString& value){
    if(Pending!=0){Show(TEXT("正在处理上一步操作"));return;}
    if(Directory.IsEmpty()){Show(TEXT("请从 OrbitAtlas.exe 启动"));return;}
    FString path=Directory/TEXT("command.json"),temp=Directory/TEXT("command.tmp");
    if(FPaths::FileExists(path)){Show(TEXT("上一项操作仍在处理中"));return;}
    auto request=MakeShared<FJsonObject>();
    request->SetStringField(TEXT("action"),action);
    request->SetStringField(TEXT("id"),id);
    request->SetStringField(TEXT("value"),value.Left(160));
    request->SetNumberField(TEXT("subject"),Subject);
    request->SetNumberField(TEXT("rev"),Revision);
    request->SetNumberField(TEXT("serial"),++Serial);
    if((action==TEXT("ui")||action==TEXT("exit")||action==TEXT("scale"))&&Sheet){
        auto fields=MakeShared<FJsonObject>();
        for(const auto& kv:Values)fields->SetStringField(kv.Key,kv.Value);
        request->SetObjectField(TEXT("fields"),fields);
        request->SetNumberField(TEXT("view"),Num(Sheet,TEXT("view")));
    }
    FString json;auto writer=TJsonWriterFactory<>::Create(&json);
    if(!FJsonSerializer::Serialize(request,writer)||!FFileHelper::SaveStringToFile(json,*temp,FFileHelper::EEncodingOptions::ForceUTF8WithoutBOM)||
        !IFileManager::Get().Move(*path,*temp,false))Show(TEXT("未能发送操作，请重试"));
    else {Pending=Serial;Waiting=0;Poll=0;}
}
void SOrbitDesk::Submit(){
    FString value=Input->GetText().ToString().TrimStartAndEnd();
    if(Tab==2){
        if(value.IsEmpty())value=TEXT("下一步学什么");
        Question=value;Send(TEXT("ask"),TEXT(""),value);
    }else if(Tab==1){
        Obj book=Item(Profile(),TEXT("books"),Selected);
        if(!book||value.IsEmpty()||!value.IsNumeric()||value.Len()>9||value.Contains(TEXT("."))||
            FCString::Atoi(*value)<0||FCString::Atoi(*value)>Num(book,TEXT("total"))){
            Show(TEXT("请输入有效的整数页码"));return;
        }
        Send(TEXT("page"),Str(book,TEXT("id")),value);
    }
}
void SOrbitDesk::UpdateInput(){
    auto book=Item(Profile(),TEXT("books"),Selected);
    bool editable=book&&Str(book,TEXT("unit"))==TEXT("页")&&Num(book,TEXT("total"))>0;
    Input->SetVisibility(Tab==2||(Tab==1&&editable)?EVisibility::Visible:EVisibility::Collapsed);
    Input->SetHintText(FText::FromString(Tab==2?TEXT("输入目标，例如「我想学分布式系统，应该先学什么？」"):TEXT("当前页码")));
    Input->SetText(FText::FromString(Tab==2?Question:FString::FromInt(Num(book,TEXT("page")))));
}
void SOrbitDesk::OpenTab(int index){
    if(Sheet)ClearSheet();
    Tab=index;Pick=0;Axis=-1;Page=0;Selected=0;Answer.Reset();Question.Reset();UpdateInput();
}
void SOrbitDesk::Act(int code){
    Idle=0;
    if(code==21){ToggleBorderless();return;}
    if(code==22){Windowed();return;}
    if(code==23){PresentationMode(true);return;}
    if(code==24||code==25||code==26){ChangeScale(code==26?100:FMath::RoundToInt(UiScale*100)+(code==24?-10:10));return;}
    if(code==27||code==28){
        if(!Pending)Send(TEXT("rating"),TEXT(""),code==28?TEXT("relative"):TEXT("absolute"));
        return;
    }
    if(code==20&&Graph){
        float w=FMath::Max(1.,Num(Graph,TEXT("width"))),h=FMath::Max(1.,Num(Graph,TEXT("height")));
        GraphScale=FMath::Min(1128/w,(669-ToolbarHeight)/h);GraphPan=P(876-w*GraphScale*.5f,(1059+ToolbarHeight-h*GraphScale)*.5f);return;
    }
    if(code==16){ReturnFromSheet();return;}
    if(code==17){ReadChart();return;}
    if(code==18||code==19){Pointer=P(876,585);ChartZoom(code==18?1.18f:.85f);return;}
    if(Pending&&code!=2)return;
    if(HasDraft&&(code>=100||code==14)){Show(TEXT("当前编辑尚未保存，请先保存或返回上一步"));return;}
    if(code>=1000){Subject=code-1000;OpenTab(0);Yaw=.46f;Pitch=.14f;Zoom=1;return;}
    if(code>=500){Pick=code-500;return;}
    if(code>=400){Selected=Page*6+code-400;UpdateInput();return;}
    if(code>=300){
        const int selected=code-300;
        if(Tab==3){
            const auto area=Item(Profile(),TEXT("areas"),selected);
            if(area)Send(TEXT("assessment"),Str(area,TEXT("name")));
        }else Axis=Axis==selected?-1:selected;
        return;
    }
    if(code>=200){OpenTab(code-200);return;}
    if(code>=100){
        static const TCHAR* actions[]={TEXT("pending"),TEXT("learned"),TEXT("topics"),TEXT("route"),TEXT("sharing"),TEXT("catalog"),
            TEXT("work"),TEXT("settings"),TEXT("assessment"),TEXT("add"),TEXT("template"),TEXT("progress"),TEXT("history")};
        if(code==113){Send(TEXT("recommend"));return;}
        if(code<113)Send(actions[code-100],Str(Item(Profile(),TEXT("books"),Selected),TEXT("id")));
        return;
    }
    auto f=Focus();
    switch(code){
        case 1:Play=!Play;Send(TEXT("motion"),TEXT(""),Play?TEXT("on"):TEXT("off"));break;
        case 2:Yaw=.46f;Pitch=.14f;Zoom=1;Axis=-1;break;
        case 3:Send(TEXT("topic"),Str(f,TEXT("id")));break;
        case 4:Send(TEXT("plan"),Str(f,TEXT("id")));break;
        case 5:Send(TEXT("topic"),Str(f,TEXT("first")));break;
        case 6:Submit();break;
        case 7:case 8:case 9:{
            FString q=code==7?TEXT("下一步学什么"):code==8?TEXT("复习薄弱项"):TEXT("我想学")+Str(Focus(),TEXT("name"));
            Input->SetText(FText::FromString(q));Submit();break;
        }
        case 10:case 11:{
            int target=FMath::Clamp(Page+(code==10?-1:1),0,FMath::Max(0,(Count(Profile(),TEXT("books"))-1)/6));
            if(target!=Page){Page=target;Selected=Page*6;UpdateInput();}
            break;
        }
        case 12:OpenTab(2);break;
        case 13:Pick=(Pick+1)%FMath::Max(Count(Profile(),TEXT("picks")),1);Axis=-1;break;
        case 14:Subject=Subject<3?3:(Subject+1)%FMath::Max(1,Count(Data,TEXT("subjects")));OpenTab(0);break;
        case 15:Send(TEXT("assessment"),Str(Item(Profile(),TEXT("areas"),Axis),TEXT("name")));break;
    }
}
void SOrbitDesk::PollFiles(){
    if(Directory.IsEmpty())return;
    auto has=[&](const TCHAR* file){return FPaths::FileExists(Directory/file);};
    auto remove=[&](const TCHAR* file){IFileManager::Get().Delete(*(Directory/file));};
    if(!Started){
        if(has(TEXT("resume.json")))ResumeView();
        Started=FFileHelper::SaveStringToFile(TEXT("ready"),*(Directory/TEXT("ready")));
    }
    if(!Pending&&has(TEXT("exit-request"))){remove(TEXT("exit-request"));RequestClose();}
    if(has(TEXT("changed"))){
        remove(TEXT("changed"));auto next=Read(TEXT("atlas.json"));
        if(next){
            const auto prior=Item(Profile(),TEXT("books"),Selected);
            FString selectedId=Str(prior,TEXT("id"));
            // Time-only refreshes update deadlines without interrupting the current question or selection.
            bool changed=Revision!=Num(next,TEXT("rev"));
            Data=next;Revision=Num(Data,TEXT("rev"));ApplySettings();
            if(!Profile())Subject=0;
            if(Selected>=Count(Profile(),TEXT("books"))){Page=0;Selected=0;}
            for(int i=0;i<Count(Profile(),TEXT("books"));i++){
                if(Str(Item(Profile(),TEXT("books"),i),TEXT("id"))==selectedId){Selected=i;Page=i/6;break;}
            }
            if(changed){Axis=-1;Pick=0;Answer.Reset();}
            auto current=Item(Profile(),TEXT("books"),Selected);
            if(Tab==1&&(Str(current,TEXT("id"))!=selectedId||
                Num(current,TEXT("page"))!=Num(prior,TEXT("page"))||Num(current,TEXT("total"))!=Num(prior,TEXT("total"))))UpdateInput();
            Invalidate(EInvalidateWidgetReason::Paint);
        }
    }
    if(has(TEXT("reply.json"))){
        auto reply=Read(TEXT("reply.json"));
        if(reply){
            remove(TEXT("reply.json"));
            if(Num(reply,TEXT("serial"))!=Pending)return;
            Pending=0;
            if(Num(reply,TEXT("subject"))!=Subject)return;
            const TSharedPtr<FJsonObject>* page=nullptr;
            if(reply->TryGetObjectField(TEXT("sheet"),page))ReplaceSheet(*page);
            if(reply->TryGetObjectField(TEXT("preview"),page)&&Sheet&&Num(*page,TEXT("view"))==Num(Sheet,TEXT("view")))
                UpdatePreview(*page);
            if(reply->HasField(TEXT("closeSheet"))){ClearSheet();Tab=PreviousTab;UpdateInput();}
            if(reply->HasField(TEXT("openSubject"))){Subject=Num(reply,TEXT("openSubject"));OpenTab(0);}
            if(reply->HasField(TEXT("normalized")))Normalized=reply->GetBoolField(TEXT("normalized"));
            if(reply->HasField(TEXT("scale")))ApplySettings();
            if(reply->HasField(TEXT("width")))ChangeResolution(Num(reply,TEXT("width")),Num(reply,TEXT("height")));
            FString msg=Str(reply,TEXT("message"));if(!msg.IsEmpty())Show(msg);
            if(Tab==2&&reply->HasField(TEXT("items"))){Pick=0;Answer=reply;}
            Invalidate(EInvalidateWidgetReason::Paint);
        }
    }
}
void SOrbitDesk::RequestClose(){
    if(Pending){Show(TEXT("操作处理中，请稍后退出"));return;}
    if(HasDraft)Send(TEXT("exit"));else FPlatformMisc::RequestExit(false);
}
void SOrbitDesk::Tick(const FGeometry& g,double now,float dt){
    SCompoundWidget::Tick(g,now,dt);
    ResizeType(g,now);
    const bool active=FSlateApplication::Get().IsActive();
    Idle+=dt;
    if(Sheet&&Num(Sheet,TEXT("poll"))>0&&!Pending&&(AutoRefresh-=dt)<0){
        AutoRefresh=1.f;SubmitSheet(Num(Sheet,TEXT("poll")));
    }
    const bool animate=Play&&(Tab==0||Tab==5||(Tab==1&&!Count(Profile(),TEXT("books"))));
    auto& app=FSlateApplication::Get();
    const double interaction=app.GetLastUserInteractionTime();
    if(LastInteraction!=interaction){if(active)Idle=0;LastInteraction=interaction;}
    const bool interacting=Dragging||Panning||Pending||Idle<1.25f;
    const bool movingPath=Graph&&PlayingLinks&&Play;
    const bool dim=!active&&Started;
    const bool quiet=!interacting&&!animate&&!movingPath&&NoticeTTL<=0;
    const int rate=dim?(Pending?12:quiet?1:2):animate||interacting?MaxFPS:movingPath?FMath::Min(MaxFPS,24):quiet?1:12;
    if(quiet){
        if(Quiet>=0.f&&(Quiet+=dt)>2.f){
            // Discard geometry scratch from the last animated scene only once on entry.
            Mesh.Vertices.Empty();Mesh.Indices.Empty();
            Field=Atlas::Scene();
            FMemory::Trim();
            Quiet=-1;
        }
    }else Quiet=0;
    if(Pending&&(Waiting+=dt)>30){Pending=0;Show(TEXT("处理超时，请核对记录后重试"));}
    if(GEngine&&rate!=MaxRate){MaxRate=rate;GEngine->SetMaxFPS(rate);}
    if(Play&&!Dragging&&(interacting||animate||movingPath))Phase+=FMath::Min(dt,.06f);
    Elapsed+=dt;NoticeTTL-=dt;Poll-=dt;
    if(Poll<=0){Poll=Pending?.035f:active?.28f:.48f;PollFiles();}
    if((active&&(animate||movingPath))||Pending||NoticeTTL>-.2f)Invalidate(EInvalidateWidgetReason::Paint);
    static const bool testing=FParse::Param(FCommandLine::Get(),TEXT("AtlasCapture"));
    if(Elapsed>1.2f&&testing&&!Directory.IsEmpty()&&FPaths::FileExists(Directory/TEXT("frame"))){
        Capture();Invalidate(EInvalidateWidgetReason::Paint);
    }
}
void SOrbitDesk::Capture(){
    // Explicit opt-in for isolated layout checks. Capture this widget only.
    FString name;if(!FFileHelper::LoadFileToString(name,*(Directory/TEXT("frame"))))return;
    IFileManager::Get().Delete(*(Directory/TEXT("frame")));
    if(name.StartsWith(TEXT("tap-"))){
        TArray<FString> parts;name.ParseIntoArray(parts,TEXT("-"));
        if(parts.Num()==3){
            Pointer=P(FCString::Atof(*parts[1]),FCString::Atof(*parts[2]));
            for(int i=Hits.Num()-1;i>=0;i--){
                auto hit=Hits[i];
                if(Over(hit.X,hit.Y,hit.W,hit.H)){Act(hit.Code);return;}
            }
        }
        return;
    }
    if(name.StartsWith(TEXT("go-"))){Act(FCString::Atoi(*name.Mid(3)));return;}
    if(name.StartsWith(TEXT("do-"))){SubmitSheet(FCString::Atoi(*name.Mid(3)));return;}
    if(name.StartsWith(TEXT("set-"))){
        FString k,v;
        if(name.Mid(4).Split(TEXT("="),&k,&v)){
            auto editor=Editors.FindRef(k).Pin();
            if(editor&&editor->GetType()==FName(TEXT("SEditableTextBox")))
                StaticCastSharedPtr<SEditableTextBox>(editor)->SetText(FText::FromString(v));
            Values.Add(k,v);UpdatePreview();
        }
        return;
    }
    if(name==TEXT("node")&&Nodes.Num()){
        Pointer=GraphPan+(Nodes[0].Pos+Nodes[0].Size*.5f)*GraphScale;
        Panning=true;PanMoved=false;
        OnMouseButtonUp(GetCachedGeometry(),FPointerEvent());
        return;
    }
    if(name==TEXT("math")){Act(1001);return;}
    if(name==TEXT("physics")){Act(1002);return;}
    if(name==TEXT("home")){Act(1000);return;}
    if(name==TEXT("reading")){Act(1000);OpenTab(1);return;}
    if(name==TEXT("scores")){OpenTab(3);return;}
    if(name==TEXT("guide")){Act(1000);OpenTab(2);Input->SetText(FText::FromString(TEXT("我想学分布式系统，应该先学什么？")));Submit();return;}
    if(name!=TEXT("snap"))return;
    TArray<FColor> pixels;FIntVector dim;
    if(FSlateApplication::Get().TakeScreenshot(AsShared(),pixels,dim)&&pixels.Num()==dim.X*dim.Y){
        for(auto& px:pixels)px.A=255;
        TArray64<uint8> buffer;
        FImageUtils::PNGCompressImageArray(dim.X,dim.Y,pixels,buffer);
        FFileHelper::SaveArrayToFile(buffer,*(Directory/TEXT("screen.png")));
    }
}
FReply SOrbitDesk::OnMouseButtonDown(const FGeometry& g,const FPointerEvent& e){
    Idle=0;Pointer=Layout(g).Design(P(g.AbsoluteToLocal(e.GetScreenSpacePosition())));
    if(e.GetEffectingButton()==EKeys::MiddleMouseButton&&OverChart()){
        Panning=true;PanMoved=true;Last=Anchor=Pointer;
        return FReply::Handled().CaptureMouse(AsShared()).SetUserFocus(AsShared());
    }
    if(e.GetEffectingButton()!=EKeys::LeftMouseButton)return FReply::Unhandled();
    for(int i=Hits.Num()-1;i>=0;i--){
        Hit h=Hits[i];
        if(Over(h.X,h.Y,h.W,h.H)){Act(h.Code);Invalidate(EInvalidateWidgetReason::Paint);return FReply::Handled();}
    }
    if(OverChart()){
        Panning=true;PanMoved=false;Last=Anchor=Pointer;
        return FReply::Handled().CaptureMouse(AsShared()).SetUserFocus(AsShared());
    }
    if(Tab==5||(Tab==0&&Over(300,188,751,622))){
        Last=Pointer;Dragging=true;
        return FReply::Handled().CaptureMouse(AsShared()).SetUserFocus(AsShared());
    }
    return FReply::Handled().SetUserFocus(AsShared());
}
FReply SOrbitDesk::OnMouseButtonUp(const FGeometry&,const FPointerEvent&){
    if(Panning&&!PanMoved&&Graph){
        for(const auto& node:Nodes){
            P v=GraphPan+node.Pos*GraphScale,s=node.Size*GraphScale;
            if(node.Action&&Over(v.X,v.Y,s.X,s.Y)){SubmitSheet(node.Action);break;}
        }
    }
    Panning=false;Dragging=false;return FReply::Handled().ReleaseMouseCapture();
}
FReply SOrbitDesk::OnMouseMove(const FGeometry& g,const FPointerEvent& e){
    const P next=Layout(g).Design(P(g.AbsoluteToLocal(e.GetScreenSpacePosition())));
    if(next==Pointer)return FReply::Unhandled();
    Idle=0;Pointer=next;
    if(Panning&&Graph){
        if((Pointer-Anchor).Size()>3)PanMoved=true;
        if(PanMoved){GraphPan+=Pointer-Last;Last=Pointer;}
    }
    if(Dragging){Yaw+=(Pointer.X-Last.X)*.012f;Pitch=FMath::Clamp(Pitch+(Pointer.Y-Last.Y)*.009f,-1.5f,1.5f);Last=Pointer;}
    bool hot=false;
    for(const auto& h:Hits)if(Over(h.X,h.Y,h.W,h.H)){hot=true;break;}
    SetCursor(hot?EMouseCursor::Hand:(Dragging||Panning)?EMouseCursor::GrabHandClosed:(OverChart()||(Tab==0&&Over(300,188,751,622)))?EMouseCursor::GrabHand:EMouseCursor::Default);
    Invalidate(EInvalidateWidgetReason::Paint);return FReply::Handled();
}
void SOrbitDesk::OnMouseLeave(const FPointerEvent& e){SCompoundWidget::OnMouseLeave(e);Pointer=P(-1,-1);Invalidate(EInvalidateWidgetReason::Paint);}
FReply SOrbitDesk::OnMouseWheel(const FGeometry& g,const FPointerEvent& e){
    Idle=0;Pointer=Layout(g).Design(P(g.AbsoluteToLocal(e.GetScreenSpacePosition())));
    if(OverChart())ChartZoom(e.GetWheelDelta()>0?1.13f:.885f);
    else if(Tab==0||Tab==5)Zoom=FMath::Clamp(Zoom+e.GetWheelDelta()*.08f,.68f,1.32f);
    else if(Tab==1)Act(e.GetWheelDelta()<0?11:10);
    Invalidate(EInvalidateWidgetReason::Paint);return FReply::Handled();
}
FReply SOrbitDesk::OnPreviewKeyDown(const FGeometry&,const FKeyEvent& e){
    // Global display shortcuts also work with a focused Slate text field.
    Idle=0;
    if(e.GetKey()==EKeys::F11||(e.IsAltDown()&&e.GetKey()==EKeys::Enter))Act(21);
    else if(e.IsControlDown()&&(e.GetKey()==EKeys::Add||e.GetKey()==EKeys::Equals))Act(25);
    else if(e.IsControlDown()&&(e.GetKey()==EKeys::Subtract||e.GetKey()==EKeys::Hyphen))Act(24);
    else if(e.IsControlDown()&&(e.GetKey()==EKeys::Zero||e.GetKey()==EKeys::NumPadZero))Act(26);
    else return FReply::Unhandled();
    Invalidate(EInvalidateWidgetReason::Paint);return FReply::Handled();
}
FReply SOrbitDesk::OnKeyDown(const FGeometry&,const FKeyEvent& e){
    Idle=0;
    if(e.GetKey()==EKeys::Escape||(e.IsAltDown()&&e.GetKey()==EKeys::Left)){
        if(Tab==4)ReturnFromSheet();else OpenTab(0);
    }else if(HasDraft)return FReply::Unhandled();
    else if(e.GetKey()==EKeys::SpaceBar)Act(1);
    else if(e.GetKey()==EKeys::F1)OpenTab(2);
    else if(e.GetKey()==EKeys::F2)OpenTab(1);
    else return FReply::Unhandled();
    Invalidate(EInvalidateWidgetReason::Paint);return FReply::Handled();
}
