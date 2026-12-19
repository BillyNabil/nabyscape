import {
  BufferGeometry, Float32BufferAttribute, Group, LatheGeometry, Mesh, MeshBasicMaterial,
  OrthographicCamera, Points, RingGeometry, Scene, ShaderMaterial, SphereGeometry,
  Vector2, Vector3, WebGLRenderer
} from 'three';

// All materials below output display colors. The reflected studio lights and horizon
// are analytic, so rotating the model never requires a cube map or a postprocess pass.
const vertexShader = /* glsl */ `
  varying vec3 vPosition, vNormal;
  void main() {
    vPosition = position;
    vNormal = normalize(normalMatrix * normal);
    gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.);
  }
`;
const shader = (uniforms, fragment) => new ShaderMaterial({
  vertexShader, uniforms,
  fragmentShader: `
    varying vec3 vPosition, vNormal;
    uniform vec3 tint;
    float bell(float t) { return exp(-t*t); }
    ${fragment}
  `
});

function metal(uniforms) {
  return shader(uniforms, /* glsl */ `
    void main() {
      vec3 n = normalize(vNormal);
      vec3 r = reflect(vec3(0.,0.,-1.), n);
      float h = r.y + r.x*.18;
      // Strip lights at different elevations, and two vertical softboxes.
      float key = smoothstep(.28,.4,h) * (1.-smoothstep(.49,.53,h));
      float bounce = bell((h+.41)*14.) + .45*bell((h+.59)*28.);
      float ceiling = smoothstep(.60,.98,h) + .5*bell((h-.67)*24.);
      float softbox = bell((r.x-.42)*8.) + .84*bell((r.x+.7)*5.);
      float line = .65*bell((r.x+.41)*48.) + .9*bell((h+.11)*60.);
      vec3 base = vec3(.027,.03,.063) + .21*tint*(1.+r.z);
      base += mix(tint,vec3(1.),.62)*(key+.94*ceiling+line);
      base += vec3(.94,.92,1.)*softbox;
      base += mix(tint,vec3(1.,.72,.73),.64)*(bounce+.54*bell((h+.96)*4.));
      base += .65*pow(1.-max(0.,n.z),5.)*tint;
      gl_FragColor = vec4(base*.91,1.);
    }
  `);
}

function glass(uniforms) {
  return shader(uniforms, /* glsl */ `
    uniform vec2 gaze, blink;
    void main() {
      vec3 n = normalize(vNormal);
      vec2 p = vPosition.xy;
      float radius = length(p);
      float edge = smoothstep(.8,.965,radius);
      float soft = clamp(.41+p.y*.45-p.x*.37,0.,1.);
      // Soft reflection on smoked glass, with a thin curved bevel.
      vec3 c = vec3(.017,.02,.046) + vec3(.11,.12,.155)*pow(soft,2.);
      float band = smoothstep(.35,.95,p.y*.84-p.x*.62 + n.x*.35);
      c += mix(tint,vec3(1.),.62)*band*.16;
      c += tint * (.075*pow(1.-soft,3.)+.15*edge);
      c += (.45*tint+.23)*bell((radius-.939)*78.)*max(0.,n.x*.6+n.y);
      c += vec3(.9,.62,.84) * bell((radius-.922)*52.)*max(0.,-p.y)*.35;
      c += vec3(.35,.34,.45)*pow(max(0.,dot(n,normalize(vec3(.28,.86,.41)))),12.);
      // Two luminous pill apertures on the front surface, each with its own eyelid.
      vec2 q = p - gaze;
      float lid = mix(blink.x,blink.y,step(0.,q.x));
      vec2 d = vec2(abs(q.x)-.218, max(0.,abs(q.y)-.166*lid));
      float dist = length(vec2(d.x,d.y/max(.14,lid)))-.073;
      c += (.11*vec3(.64,.51,1.)*bell(dist*4.)+.30*tint*bell(dist*13.)+.42*vec3(.92,.92,1.)*bell(dist*45.))*lid;
      c = mix(c,vec3(1.,.995,1.),1.-smoothstep(-.004,.004,dist));
      float grain = fract(sin(dot(gl_FragCoord.xy, vec2(13.47,78.233)))*43758.5);
      gl_FragColor = vec4(c+(grain-.5)*.009,1.);
    }
  `);
}

function buildNaby(uniforms) {
  const body = new Group();
  const chrome = metal(uniforms);
  const graphite = new MeshBasicMaterial({ color: 0x10111e });
  function shell(profile, material) {
    // Revolve a radial cross section around the face normal.
    const geometry = new LatheGeometry(profile.map(p => new Vector2(...p)), 128);
    geometry.rotateX(Math.PI / 2);
    body.add(new Mesh(geometry, material));
  }
  shell([[0,-.174],[.82,-.174],[.92,-.169],[.97,-.158],[.99,-.139],
    [.999,-.115],[1,-.084],[1.004,-.04],[1.003,.04],[1,.084],
    [.998,.118],[.99,.143],[.98,.158],[.96,.172],[.952,.175],[.947,.172],[.94,.164]], chrome);
  shell([[.996,-.098],[1.001,-.096],[1.001,-.089],[.996,-.087]], graphite);
  shell([[.95,.163],[.946,.176],[.94,.178],[.930,.178],[.92,.17]], graphite);
  shell([[.94,.177],[.937,.18],[.932,.182],[.929,.18]], chrome);
  shell([[.933,.175],[.929,.185],[.915,.192],[.897,.199],[.86,.206],
    [.78,.216],[.67,.227],[.52,.239],[.34,.248],[.17,.253],[0,.255]], glass(uniforms));
  // Recessed back with a smaller pair of engraved slits.
  shell([[0,-.179],[.85,-.179],[.88,-.175],[.88,-.174]], graphite);
  shell([[.83,-.181],[.843,-.181],[.845,-.179]], chrome);
  for (const side of [-1,1]) {
    const mark = new Mesh(new SphereGeometry(1,16,12),chrome);
    mark.scale.set(.028,.116,.012);
    mark.position.set(side*.085,0,-.179);
    body.add(mark);
  }
  return body;
}

// Sparse diffraction glints in the foreground. One draw call, no texture loads.
function stars(uniforms) {
  const data = [
    -1.36,.42,.05, 1,.83,0, .83,-.87,0, -.83,-1.09,.12, -1.10,.97,-.2,
    1.46,.25,-.5, .50,1.23,-.6, -1.45,-.98,-.8, -.34,1.08,-.4
  ];
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute(data,3));
  geometry.setAttribute('size', new Float32BufferAttribute([30,24,29,14,13,12,11,18,9],1));
  return new Points(geometry,new ShaderMaterial({
    transparent:true,depthWrite:false,uniforms,
    vertexShader: /* glsl */ `
      uniform float seconds, scale;
      attribute float size;
      void main() {
        gl_Position = projectionMatrix * modelViewMatrix * vec4(position,1.);
        gl_PointSize = scale * size * (.9+.14*sin(seconds*1.5+position.x*8.));
      }
    `,
    fragmentShader: /* glsl */ `
      void main() {
        vec2 q = abs(gl_PointCoord-.5)*2.;
        float k = max(0.,1.-length(q));
        float star = exp(-q.x*q.y*70.)*k*k;
        gl_FragColor = vec4(.94,.91,1.,min(1.,star*1.6+.28*pow(k,3.)));
      }
    `
  }));
}

function buildOrbits(uniforms) {
  const system = new Group();
  const satellites = [];
  const orb = metal(uniforms);
  for (const [radius,slope,pitch,opacity,angle,size] of [
    [1.72,.39,-1.205,.62,2.59,.064],
    [1.82,.38,-1.24,.21,-.44,.042],
    [1.44,-.6,.95,.20,1.08,.027]
  ]) {
    const ring = new Group();
    ring.rotation.order = 'ZXY';
    ring.rotation.set(pitch,0,slope);
    const line = new Mesh(new RingGeometry(radius-.0032,radius+.0032,220),
      new MeshBasicMaterial({color:0xe6ddff,transparent:true,opacity,depthWrite:false}));
    ring.add(line);
    const moon = new Mesh(new SphereGeometry(size,26,18),orb);
    ring.add(moon);
    satellites.push({moon,radius,angle});
    system.add(ring);
  }
  const glints = stars(uniforms);
  system.add(glints);
  return { system, update(time) {
    glints.rotation.z=.03*Math.sin(time*.2);
    satellites.forEach(({moon,radius,angle},index) => {
      const a = angle + time * (.08 + index*.018);
      moon.position.set(radius*Math.cos(a),radius*Math.sin(a),0);
    });
  }};
}

const palettes = {
  dusk:[.70,.62,1], aurora:[.36,.95,.96], midnight:[.49,.54,.94]
};

export function createScene(host, context, touch, paused, sky) {
  const canvas = context.canvas;
  const renderer = new WebGLRenderer({canvas, context, alpha:true, antialias:true});
  const world = new Scene();
  const camera = new OrthographicCamera(-1.95,1.95,1.7,-1.7,.1,20);
  camera.position.z = 6;
  const uniforms = {
    seconds:{value:0}, scale:{value:1},
    gaze:{value:new Vector2()}, blink:{value:new Vector2(1,1)},
    tint:{value:new Vector3(...palettes[sky])}
  };
  const naby = buildNaby(uniforms);
  const orbit = buildOrbits(uniforms);
  world.add(naby,orbit.system);
  naby.rotation.order = 'ZXY';

  let visible = true, lost = false, disposed = false;
  let frame = 0, previous = 0, time = 0, spin = 0, turn = 0, pitch = 0;
  let drag = null, swallowClick = false;
  const cursor = new Vector2();
  const gaze = new Vector2();
  const events = new AbortController();
  const listen = (target,type,handler) => target.addEventListener(type,handler,{signal:events.signal});

  function render(now) {
    frame = 0;
    if (disposed || lost || document.hidden || !visible) return;
    const elapsed = now-previous;
    if (!paused && !drag && elapsed < 1000/45-1) {
      frame = requestAnimationFrame(render);
      return;
    }
    const dt = Math.min(.055, elapsed/1000);
    previous = now;
    if (!paused) {
      time += dt;
      if (!drag) {
        spin = Math.max(0,spin-dt*1.04);
        turn *= Math.exp(-dt*5.2);
        pitch *= Math.exp(-dt*5.2);
      }
      gaze.lerp(cursor,1-Math.exp(-dt*6.5));
      const phase = (time+1)%5.7;
      const blink = 1-.94*Math.exp(-Math.pow((phase-5.4)/.068,2));
      uniforms.blink.value.set(blink,blink);
    }
    const rotation = 2*Math.PI*(1-spin*spin*(3-2*spin));
    naby.position.y = .035*Math.sin(time*1.16);
    naby.rotation.set(.08-gaze.y*.12+pitch+.04*Math.cos(time*.7),
      -.50+gaze.x*.21+turn+rotation+.055*Math.sin(time*.73),-.205+.04*Math.sin(time*.95));
    uniforms.gaze.value.set(.064*gaze.x,.062*gaze.y+.025);
    uniforms.seconds.value = time;
    orbit.system.rotation.set(.02*gaze.y,.04*gaze.x,.02*Math.sin(time*.38));
    orbit.update(time);
    renderer.render(world,camera);
    host.classList.add('loaded');
    touch.hidden = false;
    if (!paused) frame = requestAnimationFrame(render);
  }

  function requestRender() {
    if (!frame && !disposed && visible && !lost && !document.hidden) frame=requestAnimationFrame(render);
  }
  function resize() {
    const width = host.clientWidth, height = host.clientHeight;
    if (!width || !height) return;
    const ratio = Math.min(1.8, Math.max(1.4,window.devicePixelRatio || 1), 1280 / width);
    camera.top = 1.95*height/width;
    camera.bottom = -camera.top;
    camera.updateProjectionMatrix();
    uniforms.scale.value = width/700*ratio;
    renderer.setPixelRatio(ratio);
    renderer.setSize(width,height,false);
    requestRender();
  }
  function sync() {
    if (lost || !visible || document.hidden || disposed) {
      cancelAnimationFrame(frame);
      frame = 0;
    } else requestRender();
  }

  const viewport = new IntersectionObserver(([entry]) => {
    visible = entry.isIntersecting;
    sync();
  });
  const sizing = new ResizeObserver(resize);
  viewport.observe(host);
  sizing.observe(host);
  listen(document,'visibilitychange',sync);
  listen(canvas,'webglcontextlost',e => {
    e.preventDefault();
    host.classList.remove('loaded');
    touch.hidden = true;
    lost = true;
    sync();
  });
  listen(canvas,'webglcontextrestored',() => { lost=false; resize(); });
  listen(window,'pointermove',e => {
    if (!visible || lost) return;
    if (drag && e.pointerId===drag.id) {
      const dx = e.clientX-drag.x, dy = e.clientY-drag.y;
      if (Math.hypot(dx,dy)>5) swallowClick=true;
      turn = drag.turn+dx*7/host.clientWidth;
      pitch = Math.min(1.1,Math.max(-1.1,drag.pitch+dy*4/host.clientWidth));
      requestRender();
    } else if (!paused && e.pointerType!=='touch') {
      cursor.set(e.clientX/innerWidth*2-1,1-e.clientY/innerHeight*2);
    }
  });
  listen(document.documentElement,'pointerleave',() => cursor.set(0,0));
  listen(touch,'pointerdown',e => {
    if (!e.isPrimary || e.button!==0) return;
    drag={id:e.pointerId,x:e.clientX,y:e.clientY,turn,pitch};
    swallowClick=false;
    touch.setPointerCapture(e.pointerId);
  });
  listen(touch,'lostpointercapture',() => { drag=null; turn%=2*Math.PI; });
  listen(touch,'click',e => {
    if (swallowClick && e.detail>0) return;
    if (paused) {
      turn = turn===0 ? .86 : 0;
      pitch = 0;
    } else spin = 1;
    requestRender();
  });
  listen(touch,'keydown',e => {
    if (!['ArrowLeft','ArrowRight','Home'].includes(e.key)) return;
    e.preventDefault();
    turn = e.key==='Home'?0:turn+(e.key==='ArrowLeft'?-.42:.42);
    requestRender();
  });

  function dispose() {
    disposed=true;
    sync();
    events.abort();
    viewport.disconnect();
    sizing.disconnect();
    const resources = new Set();
    world.traverse(item => {
      if (item.geometry) resources.add(item.geometry);
      if (item.material) resources.add(item.material);
    });
    resources.forEach(resource=>resource.dispose());
    renderer.dispose();
  }
  listen(window,'pagehide',event => { if (!event.persisted) dispose(); });
  resize();
  return {
    pause(value) {
      paused=value;
      if (paused) { spin=0; turn=pitch=0; uniforms.blink.value.set(1,1); }
      requestRender();
    },
    tint(name) {
      uniforms.tint.value.set(...palettes[name]);
      requestRender();
    }
  };
}
