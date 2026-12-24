#!/bin/sh
# The loading page's fonts: the game's own, cut down to what Assets/WebGLTemplates/Lysogenic/index.html shows (17 KB in all).
# Run from the project folder after changing words set in Grandstander or Gochi Hand. Needs: pip install fonttools brotli
F=Assets/_Project/Resources/Fonts; O=Assets/WebGLTemplates/Lysogenic/loading
cut() { python -m fontTools.subset "$F/$1" "$3" --flavor=woff2 --output-file="$O/$2"; }
cut Grandstander-ExtraBold.ttf grandstander.woff2 "--text=Lysogenic Reload the page 0123456789%"
cut GochiHand-Regular.ttf gochi.woff2 "--text=that's you windpipe"
cut AtkinsonHyperlegible-Regular.ttf atkinson.woff2 "--unicodes=U+0020-007E,U+2019,U+2026"
