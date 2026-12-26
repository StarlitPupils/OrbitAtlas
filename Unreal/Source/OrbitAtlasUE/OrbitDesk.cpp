#include "OrbitDesk.h"
#include "Widgets/Layout/SConstraintCanvas.h"
#include "Serialization/JsonSerializer.h"
#include "Misc/FileHelper.h"
#include "ImageUtils.h"
#include "Engine/Engine.h"
#include "Framework/Application/SlateApplication.h"

using namespace Atlas;

void SOrbitDesk::Construct(const FArguments& args){
    Directory=args._Directory;
    FParse::Value(FCommandLine::Get(),TEXT("AtlasOwner="),OwnerPID);
    if(Directory.IsEmpty()||!FPaths::FileExists(Directory/TEXT("atlas.json")))Directory.Reset();
    else Data=Read(TEXT("atlas.json"));
    if(Data){Revision=Num(Data,TEXT("rev"));Play=Data->GetBoolField(TEXT("motion"));}
    SetCanTick(true);
    ChildSlot[SNew(SConstraintCanvas)
        +SConstraintCanvas::Slot().Anchors(FAnchors(0,0)).Alignment(FVector2D(0,0))
        .Offset_Lambda([this]{
            Atlas::Layout L(GetCachedGeometry());
            const bool Ask=Tab==2;
            P A=L.ToLocal(Ask?P(326,219):P(1024,545));
            return FMargin(A.X,A.Y,(Ask?918:230)*L.S,48*L.S);
        })[
            SAssignNew(Input,SEditableTextBox)
            .Font(FCoreStyle::GetDefaultFontStyle("Regular",13))
            .Padding(FMargin(12,6))
            .BackgroundColor(FLinearColor(.025,.076,.15))
            .ForegroundColor(FLinearColor::White)
            .FocusedForegroundColor(FLinearColor::White)
            .OnTextCommitted_Lambda([this](const FText&,ETextCommit::Type How){if(How==ETextCommit::OnEnter)Submit();})
        ]
    ];
    UpdateInput();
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
    if(Directory.IsEmpty()){Show(TEXT("请从 OrbitAtlas.exe 启动"));return;}
    FString path=Directory/TEXT("command.json"),temp=Directory/TEXT("command.tmp");
    if(FPaths::FileExists(path)){Show(TEXT("上一项操作仍在处理中"));return;}
    auto request=MakeShared<FJsonObject>();
    request->SetStringField(TEXT("action"),action);
    request->SetStringField(TEXT("id"),id);
    request->SetStringField(TEXT("value"),value.Left(160));
    request->SetNumberField(TEXT("subject"),Subject);
    request->SetNumberField(TEXT("rev"),Revision);
    FString json;auto writer=TJsonWriterFactory<>::Create(&json);
    if(!FJsonSerializer::Serialize(request,writer)||!FFileHelper::SaveStringToFile(json,*temp,FFileHelper::EEncodingOptions::ForceUTF8WithoutBOM)||
        !IFileManager::Get().Move(*path,*temp,false))Show(TEXT("未能发送操作，请重试"));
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
    Tab=index;Pick=0;Axis=-1;Page=0;Selected=0;Answer.Reset();Question.Reset();UpdateInput();
}
void SOrbitDesk::Act(int code){
    if(code>=1000){Subject=code-1000;OpenTab(0);Yaw=.46f;Pitch=.14f;Zoom=1;return;}
    if(code>=500){Pick=code-500;return;}
    if(code>=400){Selected=Page*6+code-400;UpdateInput();return;}
    if(code>=300){Axis=Axis==code-300?-1:code-300;return;}
    if(code>=200){OpenTab(code-200);return;}
    if(code>=100){
        static const TCHAR* actions[]={TEXT("pending"),TEXT("learned"),TEXT("topics"),TEXT("route"),TEXT("sharing"),TEXT("catalog"),
            TEXT("work"),TEXT("settings"),TEXT("assessment"),TEXT("add"),TEXT("template"),TEXT("progress"),TEXT("history")};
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
    if(!has(TEXT("atlas.json"))||has(TEXT("quit"))||(OwnerPID&&!FPlatformProcess::IsApplicationRunning(OwnerPID))){FPlatformMisc::RequestExit(false);return;}
    if(!Started){
        Started=FFileHelper::SaveStringToFile(TEXT("ready"),*(Directory/TEXT("ready")));
    }
    if(has(TEXT("changed"))){
        remove(TEXT("changed"));auto next=Read(TEXT("atlas.json"));
        if(next){
            const auto prior=Item(Profile(),TEXT("books"),Selected);
            FString selectedId=Str(prior,TEXT("id"));
            const bool editing=Input->HasKeyboardFocus()||Input->HasFocusedDescendants();
            // Time-only refreshes update deadlines without interrupting the current question or selection.
            bool changed=Revision!=Num(next,TEXT("rev"));
            Data=next;Revision=Num(Data,TEXT("rev"));Play=Data->GetBoolField(TEXT("motion"));
            if(!Profile())Subject=0;
            if(Selected>=Count(Profile(),TEXT("books"))){Page=0;Selected=0;}
            for(int i=0;i<Count(Profile(),TEXT("books"));i++){
                if(Str(Item(Profile(),TEXT("books"),i),TEXT("id"))==selectedId){Selected=i;Page=i/6;break;}
            }
            if(changed){Axis=-1;Pick=0;Answer.Reset();}
            auto current=Item(Profile(),TEXT("books"),Selected);
            if(Tab==1&&(!editing||Str(current,TEXT("id"))!=selectedId||
                Num(current,TEXT("page"))!=Num(prior,TEXT("page"))||Num(current,TEXT("total"))!=Num(prior,TEXT("total"))))UpdateInput();
            Invalidate(EInvalidateWidgetReason::Paint);
        }
    }
    if(has(TEXT("reply.json"))){
        auto reply=Read(TEXT("reply.json"));
        if(reply){
            remove(TEXT("reply.json"));
            if(Num(reply,TEXT("subject"))!=Subject)return;
            FString msg=Str(reply,TEXT("message"));if(!msg.IsEmpty())Show(msg);
            if(Tab==2&&reply->HasField(TEXT("items"))){Pick=0;Answer=reply;}
            Invalidate(EInvalidateWidgetReason::Paint);
        }
    }
}
void SOrbitDesk::Tick(const FGeometry& g,double now,float dt){
    SCompoundWidget::Tick(g,now,dt);
    const int rate=FSlateApplication::Get().IsActive()?(Play||Dragging?60:24):10;
    if(GEngine&&rate!=MaxRate){MaxRate=rate;GEngine->SetMaxFPS(rate);}
    if(Play&&!Dragging)Phase+=FMath::Min(dt,.06f);
    Elapsed+=dt;NoticeTTL-=dt;Poll-=dt;
    if(Poll<=0){Poll=.19f;PollFiles();}
    if(Play||NoticeTTL>-.2f)Invalidate(EInvalidateWidgetReason::Paint);
    if(Elapsed>1.2f&&!Directory.IsEmpty()&&FParse::Param(FCommandLine::Get(),TEXT("AtlasCapture"))&&FPaths::FileExists(Directory/TEXT("frame"))){
        Capture();Invalidate(EInvalidateWidgetReason::Paint);
    }
}
void SOrbitDesk::Capture(){
    // Explicit opt-in for isolated layout checks. Capture this widget only.
    FString name;if(!FFileHelper::LoadFileToString(name,*(Directory/TEXT("frame"))))return;
    IFileManager::Get().Delete(*(Directory/TEXT("frame")));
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
    Pointer=Layout(g).Design(P(g.AbsoluteToLocal(e.GetScreenSpacePosition())));
    if(e.GetEffectingButton()!=EKeys::LeftMouseButton)return FReply::Unhandled();
    for(int i=Hits.Num()-1;i>=0;i--){
        Hit h=Hits[i];
        if(Over(h.X,h.Y,h.W,h.H)){Act(h.Code);Invalidate(EInvalidateWidgetReason::Paint);return FReply::Handled();}
    }
    if(Tab==0&&Over(300,188,751,622)){
        Last=Pointer;Dragging=true;
        return FReply::Handled().CaptureMouse(AsShared()).SetUserFocus(AsShared());
    }
    return FReply::Handled().SetUserFocus(AsShared());
}
FReply SOrbitDesk::OnMouseButtonUp(const FGeometry&,const FPointerEvent&){
    Dragging=false;return FReply::Handled().ReleaseMouseCapture();
}
FReply SOrbitDesk::OnMouseMove(const FGeometry& g,const FPointerEvent& e){
    Pointer=Layout(g).Design(P(g.AbsoluteToLocal(e.GetScreenSpacePosition())));
    if(Dragging){Yaw+=(Pointer.X-Last.X)*.012f;Pitch=FMath::Clamp(Pitch+(Pointer.Y-Last.Y)*.009f,-1.5f,1.5f);Last=Pointer;}
    bool hot=false;
    for(const auto& h:Hits)if(Over(h.X,h.Y,h.W,h.H)){hot=true;break;}
    SetCursor(hot?EMouseCursor::Hand:Dragging?EMouseCursor::GrabHandClosed:Tab==0&&Over(300,188,751,622)?EMouseCursor::GrabHand:EMouseCursor::Default);
    Invalidate(EInvalidateWidgetReason::Paint);return FReply::Handled();
}
void SOrbitDesk::OnMouseLeave(const FPointerEvent& e){SCompoundWidget::OnMouseLeave(e);Pointer=P(-1,-1);Invalidate(EInvalidateWidgetReason::Paint);}
FReply SOrbitDesk::OnMouseWheel(const FGeometry&,const FPointerEvent& e){
    if(Tab==0)Zoom=FMath::Clamp(Zoom+e.GetWheelDelta()*.08f,.68f,1.32f);
    else if(Tab==1)Act(e.GetWheelDelta()<0?11:10);
    Invalidate(EInvalidateWidgetReason::Paint);return FReply::Handled();
}
FReply SOrbitDesk::OnKeyDown(const FGeometry&,const FKeyEvent& e){
    if(e.GetKey()==EKeys::Escape)OpenTab(0);
    else if(e.GetKey()==EKeys::SpaceBar)Act(1);
    else if(e.GetKey()==EKeys::F1)OpenTab(2);
    else if(e.GetKey()==EKeys::F2)OpenTab(1);
    else return FReply::Unhandled();
    Invalidate(EInvalidateWidgetReason::Paint);return FReply::Handled();
}
