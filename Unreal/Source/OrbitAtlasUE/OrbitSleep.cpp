#include "OrbitDesk.h"
#include "Widgets/Layout/SScrollBox.h"
#include "Serialization/JsonSerializer.h"
#include "Engine/Engine.h"
#include "Engine/GameViewportClient.h"
#include "Widgets/SWindow.h"

// Only a short-lived per-session snapshot. No model changes or implicit save.
// The host retains the matching command table and navigation stack in memory.
bool SOrbitDesk::ParkForTray(){
    if(!Started)return false;
    if(Pending){PollFiles();return false;}
    auto view=MakeShared<FJsonObject>();
    auto number=[&](const TCHAR* key,double value){view->SetNumberField(key,value);};
    number(TEXT("revision"),Revision);number(TEXT("subject"),Subject);
    number(TEXT("tab"),Tab);number(TEXT("previous"),PreviousTab);
    number(TEXT("pick"),Pick);number(TEXT("axis"),Axis);number(TEXT("selected"),Selected);
    number(TEXT("yaw"),Yaw);number(TEXT("pitch"),Pitch);number(TEXT("zoom"),Zoom);number(TEXT("phase"),Phase);
    number(TEXT("full"),IsBorderless()?1:0);
    auto size=RestoredSize;
    if(GEngine&&GEngine->GameViewport){
        if(auto window=GEngine->GameViewport->GetWindow()){
            if(!IsBorderless()&&!window->IsWindowMinimized()&&!window->IsWindowMaximized()){
                auto current=window->GetClientSizeInScreen();
                size=FIntPoint(int(current.X),int(current.Y));
            }
        }
    }
    number(TEXT("width"),size.X);number(TEXT("height"),size.Y);
    view->SetStringField(TEXT("input"),Input->GetText().ToString());
    view->SetStringField(TEXT("question"),Question);
    if(Answer)view->SetObjectField(TEXT("answer"),Answer);
    if(Sheet){
        view->SetObjectField(TEXT("sheet"),Sheet);
        auto data=MakeShared<FJsonObject>();
        for(const auto& kv:Values)data->SetStringField(kv.Key,kv.Value);
        view->SetObjectField(TEXT("fields"),data);
        Offsets.Add(Str(Sheet,TEXT("key")),Rows->GetScrollOffset());
        auto scroll=MakeShared<FJsonObject>();
        for(const auto& kv:Offsets)scroll->SetNumberField(kv.Key,kv.Value);
        view->SetObjectField(TEXT("scroll"),scroll);
        number(TEXT("panX"),GraphPan.X);number(TEXT("panY"),GraphPan.Y);number(TEXT("graph"),GraphScale);
    }
    FString json;auto writer=TJsonWriterFactory<>::Create(&json);
    auto temp=Directory/TEXT("resume.tmp");
    if(!FJsonSerializer::Serialize(view,writer)||
       !FFileHelper::SaveStringToFile(json,*temp,FFileHelper::EEncodingOptions::ForceUTF8WithoutBOM)||
       !IFileManager::Get().Move(*(Directory/TEXT("resume.json")),*temp,true)){
        IFileManager::Get().Delete(*(Directory/TEXT("park")));
        return false;
    }
    return true;
}
void SOrbitDesk::ResumeView(){
    auto view=Read(TEXT("resume.json"));
    if(!view||Num(view,TEXT("revision"))!=Revision)return;
    auto value=[&](const TCHAR* key){return Num(view,key);};
    Subject=FMath::Clamp(int(value(TEXT("subject"))),0,FMath::Max(0,Count(Data,TEXT("subjects"))-1));
    const int tab=FMath::Clamp(int(value(TEXT("tab"))),0,5);
    const int previous=FMath::Clamp(int(value(TEXT("previous"))),0,5);
    OpenTab(tab==4?(previous==4?0:previous):tab);
    Pick=int(value(TEXT("pick")));Axis=int(value(TEXT("axis")));
    Selected=FMath::Max(0,int(value(TEXT("selected"))));Page=Selected/6;
    Yaw=value(TEXT("yaw"));Pitch=value(TEXT("pitch"));Zoom=value(TEXT("zoom"));Phase=value(TEXT("phase"));
    Question=Str(view,TEXT("question"));
    const Obj* result=nullptr;
    if(view->TryGetObjectField(TEXT("answer"),result))Answer=*result;
    UpdateInput();
    Input->SetText(FText::FromString(Str(view,TEXT("input"))));
    if(tab==4&&view->TryGetObjectField(TEXT("sheet"),result)){
        auto restored=*result;
        restored->SetNumberField(TEXT("reset"),0);
        const Obj* fields=nullptr;
        if(view->TryGetObjectField(TEXT("fields"),fields)){
            for(int i=0;i<Count(restored,TEXT("rows"));i++){
                auto row=Item(restored,TEXT("rows"),i);
                for(int j=0;j<Count(row,TEXT("cells"));j++){
                    auto field=Item(row,TEXT("cells"),j);
                    FString text;
                    if((*fields)->TryGetStringField(Str(field,TEXT("key")),text))field->SetStringField(TEXT("text"),text);
                }
            }
        }
        if(view->TryGetObjectField(TEXT("scroll"),fields)){
            for(auto& pair:(*fields)->Values)Offsets.Add(pair.Key,float(pair.Value->AsNumber()));
        }
        ReplaceSheet(restored);
        GraphPan=P(value(TEXT("panX")),value(TEXT("panY")));
        GraphScale=FMath::Max(.001f,float(value(TEXT("graph"))));
    }
    int w=value(TEXT("width")),h=value(TEXT("height"));
    if(w>=800&&w<=7680&&h>=500&&h<=4320)ChangeResolution(w,h);
    if(value(TEXT("full"))>0)PresentationMode(true);
    Invalidate(EInvalidateWidgetReason::Layout);
}
