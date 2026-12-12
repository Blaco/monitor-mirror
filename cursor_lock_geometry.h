// Cursor confinement geometry in virtual desktop pixels.
#pragma once
#include <windows.h>
#include <algorithm>
#include <limits>
#include <vector>

struct CursorReach {
    LONG left, top, right, bottom;
};

inline CursorReach CursorReachFromPixels(const RECT& pixels,POINT hotspot) {
    if (IsRectEmpty(&pixels)) return {};
    return {std::max(0L,hotspot.x-pixels.left),std::max(0L,hotspot.y-pixels.top),
            std::max(0L,pixels.right-1-hotspot.x),std::max(0L,pixels.bottom-1-hotspot.y)};
}

inline RECT CursorExclusion(const RECT& target,const CursorReach& reach) {
    // Keep the hotspot out of the target and leave only a one-pixel safety
    // inset where the bitmap extends toward it. Full bitmap clearance
    // consumed the clickable strip of maximized windows.
    return {target.left-std::min(1L,reach.right),target.top-std::min(1L,reach.bottom),
            target.right+std::min(1L,reach.left),target.bottom+std::min(1L,reach.top)};
}

inline bool CursorClip(const RECT& sources,const RECT& target,const RECT& exclusion,RECT& clip) {
    RECT overlap{};
    if (IntersectRect(&overlap,&sources,&target)) return false;
    clip=sources;
    if (!IntersectRect(&overlap,&sources,&exclusion)) return true;

    // Choose the largest rectangular clip that keeps the cursor bitmap clear
    // of the target. Only consider sides that already separate both areas.
    long long bestArea=0;
    auto consider=[&](RECT candidate) {
        long long width=candidate.right-candidate.left;
        long long height=candidate.bottom-candidate.top;
        if (width>0 && height>0 && width*height>bestArea) {
            bestArea=width*height;
            clip=candidate;
        }
    };
    if (sources.right<=target.left) consider({sources.left,sources.top,exclusion.left,sources.bottom});
    if (sources.left>=target.right) consider({exclusion.right,sources.top,sources.right,sources.bottom});
    if (sources.bottom<=target.top) consider({sources.left,sources.top,sources.right,exclusion.top});
    if (sources.top>=target.bottom) consider({sources.left,exclusion.bottom,sources.right,sources.bottom});
    return bestArea>0;
}

inline bool NearestCursorPoint(POINT point,const std::vector<RECT>& sources,const RECT& exclusion,POINT& nearest) {
    double best=std::numeric_limits<double>::infinity();
    auto consider=[&](const RECT& rect) {
        if (rect.left>=rect.right || rect.top>=rect.bottom) return;
        POINT candidate{std::clamp(point.x,rect.left,rect.right-1),
                        std::clamp(point.y,rect.top,rect.bottom-1)};
        double dx=double(point.x)-candidate.x,dy=double(point.y)-candidate.y;
        double distance=dx*dx+dy*dy;
        if (distance<best) {best=distance; nearest=candidate;}
    };
    for (const RECT& screen:sources) {
        RECT overlap{};
        if (!IntersectRect(&overlap,&screen,&exclusion)) consider(screen);
        else {
            consider({screen.left,screen.top,overlap.left,screen.bottom});
            consider({overlap.right,screen.top,screen.right,screen.bottom});
            consider({overlap.left,screen.top,overlap.right,overlap.top});
            consider({overlap.left,overlap.bottom,overlap.right,screen.bottom});
        }
    }
    return best<std::numeric_limits<double>::infinity();
}
