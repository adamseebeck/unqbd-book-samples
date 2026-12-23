export function draw(canvas, values) {
    const g = canvas.getContext("2d");
    g.clearRect(0, 0, canvas.width, canvas.height);
    g.fillStyle = "#007acc";
    values.forEach((v, i) => g.fillRect(i * 50 + 10, canvas.height - v, 40, v));
}
