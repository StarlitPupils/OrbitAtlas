using System;
using System.Collections.Generic;
using System.Windows.Input;
using System.Windows.Threading;

namespace Orbit {
internal partial class MainWindow {
    readonly Stack<Action> backStack=new Stack<Action>();
    void Remember(){
        var savedBranch=branchPath;var savedOverview=overviewPath;
        var previous=subject;string tab=page,topic=selectedTopic,axis=selectedArea,area=mapArea,branch=mapBranch;
        string search=librarySearch,category=libraryCategory,sort=libraryOrder,poolQ=poolSearch,poolA=poolArea,mapQ=treeSearch;
        int roadmap=roadTab, poolN=poolPage, shelfN=shelfPage, level=levelFilter;
        double zoom=mapZoom,scroll=scroller.VerticalOffset;bool pool=poolMode,fitAll=mapFitAll;
        var mapReturn=mapBack;string routeA=routeArea;int layer=routeLayer;bool support=routeSupport,overview=routeOverview,all=routeAllLinks;
        var savedLinks=sharingView.Copy();var catalog=catalogView.Copy();bool normalized=normalizedRecommendations;
        var graphView=currentMap??currentRoute;
        double x=graphView==null?0:graphView.HorizontalOffset,y=graphView==null?0:graphView.VerticalOffset;
        backStack.Push(()=>{
            branchPath=savedBranch;overviewPath=savedOverview;
            subject=previous;page=tab;selectedTopic=topic;selectedArea=axis;mapArea=area;mapBranch=branch;
            librarySearch=search;libraryCategory=category;libraryOrder=sort;poolSearch=poolQ;poolArea=poolA;treeSearch=mapQ;
            roadTab=roadmap;poolPage=poolN;shelfPage=shelfN;levelFilter=level;mapZoom=zoom;mapFitAll=fitAll;poolMode=pool;
            mapBack=mapReturn;routeArea=routeA;routeLayer=layer;routeSupport=support;routeOverview=overview;routeAllLinks=all;sharingView=savedLinks.Copy();catalogView=catalog.Copy();normalizedRecommendations=normalized;
            Render();var viewport=currentMap??currentRoute;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
                scroller.ScrollToVerticalOffset(scroll);
                if(viewport!=null&&viewport==(currentMap??currentRoute)){viewport.ScrollToHorizontalOffset(x);viewport.ScrollToVerticalOffset(y);}
            }));
        });
    }
    void GoBack(){
        var up=branchUp??overviewUp;
        if(page=="能力评估"&&up!=null){up();return;}
        if(backStack.Count>0){note.Visibility=System.Windows.Visibility.Collapsed;backStack.Pop()();}
    }
    void BackKey(object sender,KeyEventArgs e){
        if(!writing&&e.Key==Key.System&&e.SystemKey==Key.Left&&Keyboard.Modifiers==ModifierKeys.Alt){GoBack();e.Handled=true;}
    }
}
}
