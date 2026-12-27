#include "OrbitDesk.h"
#include "Brushes/SlateRoundedBoxBrush.h"
#include "Widgets/Layout/SBorder.h"
#include "Widgets/Layout/SBox.h"
#include "Widgets/Layout/SScaleBox.h"
#include "Widgets/Layout/SScrollBox.h"
#include "Widgets/Notifications/SProgressBar.h"
#include "Widgets/Text/STextBlock.h"
#include "Widgets/Input/SButton.h"
#include "Widgets/Input/SMultiLineEditableTextBox.h"
#include "Widgets/SBoxPanel.h"
#include "Engine/Engine.h"
#include "GameFramework/GameUserSettings.h"
#include "Engine/GameViewportClient.h"
#include "Widgets/SWindow.h"
#include "Framework/Application/SlateApplication.h"

using namespace Atlas;

namespace {
FLinearColor Colour(uint32 c){return FLinearColor::FromSRGBColor(Ink(c));}
FButtonStyle Chip(uint32 bg,uint32 border,uint32 hover){
    FButtonStyle style;
    style.SetNormal(FSlateRoundedBoxBrush(Colour(bg),8.f,Colour(border),1.f))
         .SetHovered(FSlateRoundedBoxBrush(Colour(hover),8.f,Colour(0x70dafa),1.f))
         .SetPressed(FSlateRoundedBoxBrush(Colour(hover),8.f,Colour(0xffffff),1.f))
         .SetNormalPadding(FMargin(0)).SetPressedPadding(FMargin(0,1,0,0));
    return style;
}
}

void SOrbitDesk::InitializeStudio(){
    TextField=FCoreStyle::Get().GetWidgetStyle<FEditableTextBoxStyle>("NormalEditableTextBox");
    TextField.SetBackgroundImageNormal(FSlateRoundedBoxBrush(Colour(0x08192c),8.f,Colour(0x2d4f68),1.f))
             .SetBackgroundImageHovered(FSlateRoundedBoxBrush(Colour(0x0d2339),8.f,Colour(0x4e7ca0),1.f))
             .SetBackgroundImageFocused(FSlateRoundedBoxBrush(Colour(0x0b2237),8.f,Colour(Cyan),1.f));
    Secondary=Chip(0x11283f,0x284961,0x184561);
    Primary=Chip(0x55def1,0x70f4ff,0xb2f8ff);
    Warning=Chip(0x312335,0x724455,0x512e40);
    SAssignNew(Scale,SScaleBox).Stretch(EStretch::ScaleToFit).StretchDirection(EStretchDirection::Both)
    [
        SAssignNew(Paper,SBox).WidthOverride(1136).HeightOverride(681)
        [
            SAssignNew(Rows,SScrollBox).AllowOverscroll(EAllowOverscroll::No)
            .ScrollBarThickness(FVector2D(7,7)).ScrollBarPadding(FMargin(4,0,0,0))
        ]
    ];
    Scale->SetVisibility(EVisibility::Collapsed);
}

void SOrbitDesk::ApplySettings(){
    if(!Data)return;
    Play=Data->GetBoolField(TEXT("motion"));
    MaxFPS=FMath::Clamp(int(Num(Data,TEXT("fps"))),24,90);
    Normalized=Num(Data,TEXT("relative"))>0;
    float next=FMath::Clamp(float(Num(Data,TEXT("scale")))*.01f,.8f,1.5f);
    if(!FMath::IsNearlyEqual(next,UiScale)){
        UiScale=next;
        RefreshType();
    }
}
void SOrbitDesk::ResizeType(const FGeometry& geometry,double now){
    if(geometry.GetLocalSize().X<1||geometry.GetLocalSize().Y<1)return;
    // Only reflow at stable breakpoints. Slate handles fractional zoom within
    // each band without rebuilding the document during every resize frame.
    const float unit=Layout(geometry).PixelScale();
    const float next=FMath::Clamp(FMath::RoundToFloat(8.f*.93f/unit)/8.f,1.f,1.5f);
    if(next!=PendingBoost){PendingBoost=next;LastResize=now;}
    if(next==ReadBoost||(Started&&now-LastResize<.14))return;
    ReadBoost=next;
    RefreshType();
}
void SOrbitDesk::RefreshType(){
    if(Input)Input->SetFont(Typeface(17.f*FMath::Min(1.5f,UiScale*ReadBoost)));
    if(Sheet){
        FString activeField;
        for(const auto& pair:Editors){
            auto editor=pair.Value.Pin();
            if(editor&&(editor->HasKeyboardFocus()||editor->HasFocusedDescendants())){
                activeField=pair.Key;
                break;
            }
        }
        const float offset=Rows->GetScrollOffset();
        // The command view stays live. Carry values from the current editors,
        // not the last values saved to disk, into the new row layout.
        for(int i=0;i<Count(Sheet,TEXT("rows"));i++){
            auto row=Item(Sheet,TEXT("rows"),i);
            for(int j=0;j<Count(row,TEXT("cells"));j++){
                auto field=Item(row,TEXT("cells"),j);
                if(auto val=Values.Find(Str(field,TEXT("key"))))field->SetStringField(TEXT("text"),*val);
            }
        }
        float old=ToolbarHeight;
        SetSheetSize();
        if(Graph)GraphPan.Y+=(ToolbarHeight-old)*.5f;
        BuildRows();
        Rows->SetScrollOffset(offset);
        if(!activeField.IsEmpty()){
            if(auto editor=Editors.FindRef(activeField).Pin())
                FSlateApplication::Get().SetKeyboardFocus(editor,EFocusCause::SetDirectly);
        }
    }
    Invalidate(EInvalidateWidgetReason::Layout);
}
void SOrbitDesk::ChangeScale(int percent){
    if(!Pending)Send(TEXT("scale"),TEXT(""),FString::FromInt(FMath::Clamp(percent,80,150)));
}
float SOrbitDesk::PaperZoom()const{
    const float zoom=UiScale+(ReadBoost-1.f)*(.5f+.5f*UiScale);
    return Graph?FMath::Min(zoom,FMath::Max(ReadBoost,1.20f)):zoom;
}
void SOrbitDesk::SetSheetSize(){
    const float scale=PaperZoom();
    ToolbarHeight=Graph?FMath::Max(112.f,116.f*scale):108.f;
    Paper->SetWidthOverride(1136.f/scale);
    Paper->SetHeightOverride((Graph?ToolbarHeight:681.f)/scale);
}
bool SOrbitDesk::IsBorderless()const{
    if(GEngine&&GEngine->GameViewport){
        if(auto window=GEngine->GameViewport->GetWindow())return window->GetWindowMode()!=EWindowMode::Windowed;
    }
    return false;
}
void SOrbitDesk::ToggleBorderless(){
    PresentationMode(!IsBorderless());
}
void SOrbitDesk::Windowed(){
    if(!GEngine||!GEngine->GameViewport)return;
    auto window=GEngine->GameViewport->GetWindow();
    if(!window)return;
    if(IsBorderless()&&RestoredSize.X>=800){
        ChangeResolution(RestoredSize.X,RestoredSize.Y);
        return;
    }
    const FSlateRect work=FSlateApplication::Get().GetWorkArea(window->GetRectInScreen());
    ChangeResolution(FMath::Max(960,int((work.Right-work.Left)*.82f)),FMath::Max(540,int((work.Bottom-work.Top)*.82f)));
}
void SOrbitDesk::PresentationMode(bool on){
    if(!on){Windowed();return;}
    if(!GEngine||!GEngine->GameViewport||IsBorderless())return;
    auto window=GEngine->GameViewport->GetWindow();
    auto* settings=GEngine->GetGameUserSettings();
    if(!settings||!window)return;
    if(!window->IsWindowMaximized()){
        const auto size=window->GetClientSizeInScreen();
        RestoredSize=FIntPoint(FMath::RoundToInt(size.X),FMath::RoundToInt(size.Y));
    }
    window->SetWindowMode(EWindowMode::WindowedFullscreen);
    settings->SetFullscreenMode(EWindowMode::WindowedFullscreen);
    settings->SetScreenResolution(settings->GetDesktopResolution());
    settings->ApplyResolutionSettings(false);
    settings->ConfirmVideoMode();
}
void SOrbitDesk::ChangeResolution(int width,int height){
    if(!GEngine||!GEngine->GameViewport)return;
    auto* settings=GEngine->GetGameUserSettings();
    auto window=GEngine->GameViewport->GetWindow();
    if(!settings||!window||width<800||height<500)return;
    const auto work=FSlateApplication::Get().GetWorkArea(window->GetRectInScreen());
    const int ww=int(work.Right-work.Left),wh=int(work.Bottom-work.Top);
    // Always leave borderless/maximized mode, even when the pixel request stays the same.
    if(IsBorderless())window->SetWindowMode(EWindowMode::Windowed);
    if(window->IsWindowMaximized())window->Restore();
    if(ww>=960&&wh>=540){
        const float dpi=FMath::Max(1.f,window->GetDPIScaleFactor());
        width=FMath::Min(width,FMath::Max(960,ww-int(22*dpi)));
        height=FMath::Min(height,FMath::Max(540,wh-int(54*dpi)));
    }
    RestoredSize=FIntPoint(width,height);
    settings->SetFullscreenMode(EWindowMode::Windowed);
    settings->SetScreenResolution(RestoredSize);
    settings->ApplyResolutionSettings(false);
    settings->ConfirmVideoMode();
    window->Resize(FVector2D(width,height));
    if(ww>0&&wh>0)window->MoveWindowTo(FVector2D(work.Left+FMath::Max(0,(ww-width-16)/2),work.Top+FMath::Max(0,(wh-height-40)/2)));
}
void SOrbitDesk::SubmitSheet(int ID){
    if(!Sheet||Pending)return;
    Offsets.Add(Str(Sheet,TEXT("key")),Rows->GetScrollOffset());
    Send(TEXT("ui"),FString::FromInt(ID));
}
void SOrbitDesk::ReturnFromSheet(){
    if(!Sheet||Pending)return;
    if(Num(Sheet,TEXT("back"))){SubmitSheet(0);return;}
    ClearSheet();Tab=PreviousTab;UpdateInput();
    FSlateApplication::Get().SetKeyboardFocus(AsShared());
    Invalidate(EInvalidateWidgetReason::Layout);
}
void SOrbitDesk::ClearPreview(){
    PreviewCell.Reset();PreviewTitle.Reset();PreviewDetail.Reset();PreviewMeter.Reset();
}
// Only change the three display widgets. Replacing the sheet would discard
// scroll/focus and input typed while the service was computing the forecast.
void SOrbitDesk::UpdatePreview(const Obj& result){
    if(!PreviewCell||!PreviewTitle||!PreviewMeter||!PreviewDetail)return;
    if(result)PreviewCell->SetObjectField(TEXT("data"),result);
    const Obj* data=nullptr;
    if(!PreviewCell->TryGetObjectField(TEXT("data"),data))return;
    const auto& info=*data;
    const bool dirty=Values.FindRef(TEXT("page"))!=Str(info,TEXT("page"))||
                     Values.FindRef(TEXT("total"))!=Str(info,TEXT("total"));
    const bool error=!dirty&&Num(info,TEXT("error"))!=0;
    const FString headline=dirty?TEXT("进度已修改   ·   等待预览"):Str(info,TEXT("headline"));
    const FString detail=dirty?TEXT("点击「预览进度」重新计算，保存记录后生效。"):Str(info,TEXT("detail"));
    PreviewTitle->SetColorAndOpacity(Colour(error?0xffbc86:Tone()));
    PreviewTitle->SetText(FText::FromString(headline));
    PreviewDetail->SetText(FText::FromString(detail));
    const float fraction=dirty||error?0.f:FMath::Clamp(float(Num(info,TEXT("fraction"))),0.f,1.f);
    PreviewMeter->SetPercent(TOptional<float>(fraction));
}

void SOrbitDesk::ClearSheet(){
    ClearPreview();
    Panning=false;HasDraft=false;
    Edges.Reset();Nodes.Reset();Graph.Reset();Sheet.Reset();Values.Reset();Editors.Reset();Offsets.Reset();
    Rows->ClearChildren();Scale->SetVisibility(EVisibility::Collapsed);
}
void SOrbitDesk::ReplaceSheet(const Obj& next){
    if(Tab!=4){PreviousTab=Tab;Tab=4;Input->SetVisibility(EVisibility::Collapsed);}
    Sheet=next;AutoRefresh=1.f;
    HasDraft=Num(Sheet,TEXT("editing"))!=0;
    const Obj* graph=nullptr;
    Graph=Sheet->TryGetObjectField(TEXT("graph"),graph)?*graph:Obj();
    SetSheetSize();
    ReadChart();
    Scale->SetVisibility(EVisibility::Visible);
    BuildRows();
    FSlateApplication::Get().SetKeyboardFocus(AsShared());
    Invalidate(EInvalidateWidgetReason::Layout);
}

// Rows carry only typed data, never executable code or markup. Action and field
// identifiers are bound to one revision of one local view by the data service.
void SOrbitDesk::BuildRows(){
    static const FSlateRoundedBoxBrush tile(Colour(0x0c1d32),11.f,Colour(0x1e3952),1.f);
    static const FSlateRoundedBoxBrush header(Colour(0x102940),11.f,Colour(0x26516a),1.f);
    ClearPreview();Values.Reset();Editors.Reset();
    Rows->ClearChildren();
    const int submit=Num(Sheet,TEXT("enter"));
    const float renderScale=FMath::Max(.5f,Layout(GetCachedGeometry()).PixelScale()*PaperZoom());
    const float gap=Graph?6.f:10.f;
    const float padding=Graph?7.f:11.f;
    const auto measure=FSlateApplication::Get().GetRenderer()->GetFontMeasureService();
    const auto buttonFace=Typeface(16,true),bodyFace=Typeface(18),mutedFace=Typeface(16);
    const auto titleFace=Typeface(22,true),tagFace=Typeface(17,true);
    for(int i=0;i<Count(Sheet,TEXT("rows"));++i){
        auto row=Item(Sheet,TEXT("rows"),i);
        int tone=Num(row,TEXT("tone"));
        // Greedy wrapping keeps controls reachable at high text scales and long CJK titles.
        auto lines=SNew(SVerticalBox);
        auto bar=SNew(SHorizontalBox);
        float used=0;
        const float available=1136.f/PaperZoom()-(tone?66.f:32.f);
        for(int j=0;j<Count(row,TEXT("cells"));++j){
            auto field=Item(row,TEXT("cells"),j);
            auto kind=Str(field,TEXT("kind")),text=Str(field,TEXT("text")),key=Str(field,TEXT("key"));
            float width=FMath::Min(float(Num(field,TEXT("w"))),available);
            int id=Num(field,TEXT("id"));
            TSharedPtr<SWidget> child;
            if(kind==TEXT("input")||kind==TEXT("memo")){
                Values.Add(key,text);
                auto changed=[this,key](const FText& value){
                    Values.Add(key,value.ToString().Left(6000));
                    if(key==TEXT("page")||key==TEXT("total"))UpdatePreview();
                };
                auto font=bodyFace;
                if(kind==TEXT("memo")){
                    TSharedPtr<SMultiLineEditableTextBox> memo;
                    child=SNew(SBox).HeightOverride(110)[SAssignNew(memo,SMultiLineEditableTextBox).Style(&TextField)
                        .Text(FText::FromString(text)).AutoWrapText(true).Font(font)
                        .Padding(FMargin(12,8)).ForegroundColor(Colour(White)).BackgroundColor(FLinearColor::White)
                        .HintText(FText::FromString(Str(field,TEXT("hint")))).OnTextChanged_Lambda(changed)];
                    Editors.Add(key,memo);
                }else{
                    TSharedPtr<SEditableTextBox> entry;
                    child=SNew(SBox).MinDesiredHeight(42)[SAssignNew(entry,SEditableTextBox).Style(&TextField)
                        .Text(FText::FromString(text)).Font(font).Padding(FMargin(12,7))
                        .ForegroundColor(Colour(White)).FocusedForegroundColor(Colour(White))
                        .BackgroundColor(FLinearColor::White).SelectAllTextWhenFocused(true)
                        .HintText(FText::FromString(Str(field,TEXT("hint"))))
                        .OnTextChanged_Lambda(changed).OnTextCommitted_Lambda([this,submit](const FText&,ETextCommit::Type how){
                            if(how==ETextCommit::OnEnter&&submit>0)SubmitSheet(submit);
                        })];
                    Editors.Add(key,entry);
                }
            }else if(id>0){
                bool main=kind==TEXT("main"),warning=kind==TEXT("warn");
                // Match the line's actual Slate layout scale. After rasterization
                // a four-glyph caption can be wider than its unscaled estimate.
                const float labelWidth=measure->Measure(text,buttonFace,renderScale).X/renderScale;
                const float desired=FMath::CeilToFloat(labelWidth)+2*padding+5.f;
                width=FMath::Min(available,FMath::Max(width,desired));
                auto label=SNew(STextBlock).Text(FText::FromString(text)).Font(buttonFace)
                    .ColorAndOpacity(Colour(main?0x051929:warning?0xffadac:Tone())).Justification(ETextJustify::Center)
                    .AutoWrapText(desired>available).WrappingPolicy(ETextWrappingPolicy::AllowPerCharacterWrapping);
                child=SNew(SBox).MinDesiredHeight(39)[SNew(SButton)
                    .ButtonStyle(main?&Primary:warning?&Warning:&Secondary)
                    .HAlign(HAlign_Center).VAlign(VAlign_Center).ContentPadding(FMargin(padding,6))
                    .OnClicked_Lambda([this,id](){SubmitSheet(id);return FReply::Handled();})[label]];
            }else if(kind==TEXT("preview")){
                PreviewCell=field;
                // Keep the controls below the preview still while alternating
                // between a forecast, an input hint and a validation error.
                const float detailHeight=FMath::CeilToFloat(2.4f*measure->GetMaxCharacterHeight(mutedFace,renderScale)/renderScale);
                const float labelHeight=available<590.f?FMath::CeilToFloat(2.1f*measure->GetMaxCharacterHeight(tagFace,renderScale)/renderScale):0.f;
                child=SNew(SVerticalBox)
                    +SVerticalBox::Slot().AutoHeight()[
                        SNew(SBox).MinDesiredHeight(labelHeight)[
                            SAssignNew(PreviewTitle,STextBlock).Font(tagFace).WrapTextAt(available)
                            .WrappingPolicy(ETextWrappingPolicy::AllowPerCharacterWrapping)]]
                    +SVerticalBox::Slot().AutoHeight().Padding(0,8,0,7)[
                        SNew(SBox).HeightOverride(6)[SAssignNew(PreviewMeter,SProgressBar)
                            .Percent(0.f).FillColorAndOpacity(Colour(Tone()))]]
                    +SVerticalBox::Slot().AutoHeight()[
                        SNew(SBox).MinDesiredHeight(detailHeight)[
                            SAssignNew(PreviewDetail,STextBlock).Font(mutedFace).ColorAndOpacity(Colour(Soft))
                            .WrapTextAt(available).LineHeightPercentage(1.14f)
                            .WrappingPolicy(ETextWrappingPolicy::AllowPerCharacterWrapping)]];
                UpdatePreview();
            }else if(kind==TEXT("meter")){
                float q=FMath::Clamp(float(Num(field,TEXT("value"))),0.f,1.f);
                child=SNew(SBox).HeightOverride(7)[SNew(SProgressBar).Percent(q).FillColorAndOpacity(Colour(Tone()))];
            }else{
                bool large=kind==TEXT("title"),small=kind==TEXT("muted"),accent=kind==TEXT("tag");
                child=SNew(STextBlock).Text(FText::FromString(text)).AutoWrapText(true).WrappingPolicy(ETextWrappingPolicy::AllowPerCharacterWrapping)
                    .Font(large?titleFace:small?mutedFace:accent?tagFace:bodyFace)
                    .LineHeightPercentage(1.14f).ColorAndOpacity(Colour(large?White:small?Muted:accent?Tone():Soft));
            }
            const float needed=width>0?width:
                kind==TEXT("input")?160.f:kind==TEXT("meter")?72.f:kind==TEXT("title")?192.f:142.f;
            if(used>0&&used+gap+needed>available){
                lines->AddSlot().AutoHeight().Padding(0,0,0,7)[bar];
                bar=SNew(SHorizontalBox);used=0;
            }
            const float pad=used>0?gap:0.f;
            used+=needed+pad;
            if(width>0)bar->AddSlot().AutoWidth().VAlign(VAlign_Center).Padding(pad,0,0,0)
                [SNew(SBox).WidthOverride(width)[child.ToSharedRef()]];
            else bar->AddSlot().FillWidth(1).VAlign(VAlign_Center).Padding(pad,0,0,0)[child.ToSharedRef()];
        }
        lines->AddSlot().AutoHeight()[bar];
        if(tone)Rows->AddSlot().Padding(0,0,4,Graph?4:9)[SNew(SBorder).BorderImage(tone==2?&header:&tile).Padding(FMargin(18,13))[lines]];
        else Rows->AddSlot().Padding(1,2,4,Graph?4:11)[lines];
    }
    Rows->SetScrollOffset(Num(Sheet,TEXT("reset"))?0:Offsets.FindRef(Str(Sheet,TEXT("key"))));
}
