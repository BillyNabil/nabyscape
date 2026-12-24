# OpenScape website

The [home page](https://github.com/rc9b8hcntp-svg/openscape) and [searchable guide](https://github.com/rc9b8hcntp-svg/openscape/blob/main/docs/guide.md) are static files. This directory is the entire Vercel deployment. There is no runtime package install, external CDN, analytics, audio capture or provider call.

## Local preview

Run these commands from the repository root in separate terminals.

```powershell
python -m http.server 8124 --bind 127.0.0.1 --directory website
node tools/check-website.mjs
```

Visit [localhost](http://127.0.0.1:8124/) and [the guide](http://127.0.0.1:8124/docs/). The browser uses relative site routes and dynamically imports the local scene module over HTTP.

## Updating the model

The source is [scene.js](../tools/site-3d/scene.js). Rebuild the browser module only when the model or its dependencies change. Commit the resulting `assets/naby-scene.js` with the source. Keep the Three.js MIT notice in `assets/three-LICENSE.txt`.

```powershell
npm ci --prefix tools/site-3d
npm --prefix tools/site-3d run build
node tools/check-website.mjs
```

## Regression checklist

- At 320, 390, 768, 1024 and 1440 px, check text fit, mobile menu, keyboard focus, and anchor targets. Test the three skies, pause, reduced motion, pointer rotation, a tab switch and WebGL disabled.
- Verify play, next, previous and seek across all dock sizes. Test the timer across a tab switch. Check that changing widgets preserves a note and reloading clears it. Demo tracks are silent.
- Confirm the video opens both from Watch demo and `/#film`, closes with Escape and stops playing. Check the feature gallery and all four Windows download links against the published release.
- Search the guide with /, test multiple words, a zero-result query, Enter, Escape, direct links and browser history.
- When releasing a desktop build, update the website package links, release notes, supported versions and guide together. Keep source-only changes separate from the published packages.

## Deployment

The linked Vercel project is `openscape`. Its project link stays in the ignored `.vercel/` directory. Production deployment is independent of GitHub. After verifying the project with the Vercel CLI, deploy the contents of `website/` from that directory and check the public home and guide. A site update does not create a desktop release.
