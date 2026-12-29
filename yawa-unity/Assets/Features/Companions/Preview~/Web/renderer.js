// Core'un ürettiği köşe renkli üçgenleri çizer. Unity tarafında aynı veriyi UI Toolkit çizer.
export function createRenderer(canvas) {
  const gl = canvas.getContext('webgl', { antialias: true, alpha: true, premultipliedAlpha: true, preserveDrawingBuffer: true });
  if (!gl) throw new Error('WebGL açılamadı');
  const compile = (type, source) => {
    const shader = gl.createShader(type);
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(shader));
    return shader;
  };
  const program = gl.createProgram();
  gl.attachShader(program, compile(gl.VERTEX_SHADER, 'attribute vec2 p;attribute vec4 c;uniform vec4 view;varying vec4 v;void main(){v=vec4(c.rgb*c.a,c.a);gl_Position=vec4(p*view.xy+view.zw,0.,1.);}'));
  gl.attachShader(program, compile(gl.FRAGMENT_SHADER, 'precision mediump float;varying vec4 v;void main(){gl_FragColor=v;}'));
  gl.linkProgram(program);
  gl.useProgram(program);
  const vertexBuffer = gl.createBuffer(), indexBuffer = gl.createBuffer();
  const position = gl.getAttribLocation(program, 'p'), color = gl.getAttribLocation(program, 'c'), view = gl.getUniformLocation(program, 'view');
  gl.bindBuffer(gl.ARRAY_BUFFER, vertexBuffer);
  gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, indexBuffer);
  gl.enableVertexAttribArray(position);
  gl.enableVertexAttribArray(color);
  gl.enable(gl.BLEND);
  gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
  // Kalıcı katmanlar: her birinin kendi belleği vardır, değişmeyen katman yeniden yüklenmez.
  const layers = {};
  return {
    upload(name, points, inks, indices) {
      const layer = layers[name] ??= { points: gl.createBuffer(), inks: gl.createBuffer(), indices: gl.createBuffer(), count: 0 };
      layer.count = indices.byteLength / 2;
      gl.bindBuffer(gl.ARRAY_BUFFER, layer.points);
      gl.bufferData(gl.ARRAY_BUFFER, points, gl.DYNAMIC_DRAW);
      gl.bindBuffer(gl.ARRAY_BUFFER, layer.inks);
      gl.bufferData(gl.ARRAY_BUFFER, inks, gl.DYNAMIC_DRAW);
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, layer.indices);
      gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, indices, gl.DYNAMIC_DRAW);
    },
    drawLayer(name, x, y, scale) {
      const layer = layers[name];
      if (!layer?.count) return;
      gl.bindBuffer(gl.ARRAY_BUFFER, layer.points);
      gl.vertexAttribPointer(position, 2, gl.FLOAT, false, 0, 0);
      gl.bindBuffer(gl.ARRAY_BUFFER, layer.inks);
      gl.vertexAttribPointer(color, 4, gl.FLOAT, false, 0, 0);
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, layer.indices);
      gl.uniform4f(view, 2 * scale / canvas.width, -2 * scale / canvas.height, 2 * x / canvas.width - 1, 1 - 2 * y / canvas.height);
      gl.drawElements(gl.TRIANGLES, layer.count, gl.UNSIGNED_SHORT, 0);
    },
    clear() {
      gl.viewport(0, 0, canvas.width, canvas.height);
      gl.disable(gl.SCISSOR_TEST);
      gl.clearColor(0, 0, 0, 0);
      gl.clear(gl.COLOR_BUFFER_BIT);
    },
    // x, y: ayak noktasının tuvaldeki pikseli; scale: birim başına piksel; floor: altı kesilir
    draw(vertices, indices, count, x, y, scale, floor = canvas.height) {
      gl.enable(gl.SCISSOR_TEST);
      gl.scissor(0, canvas.height - floor, canvas.width, floor);
      gl.bufferData(gl.ARRAY_BUFFER, vertices, gl.DYNAMIC_DRAW);
      gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, indices, gl.DYNAMIC_DRAW);
      gl.vertexAttribPointer(position, 2, gl.FLOAT, false, 24, 0);
      gl.vertexAttribPointer(color, 4, gl.FLOAT, false, 24, 8);
      gl.uniform4f(view, 2 * scale / canvas.width, -2 * scale / canvas.height, 2 * x / canvas.width - 1, 1 - 2 * y / canvas.height);
      gl.drawElements(gl.TRIANGLES, count, gl.UNSIGNED_SHORT, 0);
    },
  };
}
