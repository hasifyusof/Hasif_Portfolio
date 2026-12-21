const svgNamespace = "http://www.w3.org/2000/svg";
const palette = ["#d6f27a", "#83c8b3", "#e7a080", "#8ab5e8", "#d8a5e8", "#f2cd72"];

export function renderChart(container, result) {
    if (!container) return;
    container.replaceChildren();
    const width = 900;
    const height = 450;
    const margin = { top: 52, right: 32, bottom: 104, left: 76 };
    const plotWidth = width - margin.left - margin.right;
    const plotHeight = height - margin.top - margin.bottom;
    const svg = element("svg", {
        viewBox: `0 0 ${width} ${height}`,
        role: "img",
        "aria-label": `${result.configuration.title}, ${result.points.length} data points`,
        preserveAspectRatio: "xMidYMid meet"
    });
    svg.classList.add("insight-chart-svg");
    svg.append(element("title", {}, result.configuration.title));
    svg.append(element("text", { x: width / 2, y: 30, "text-anchor": "middle", class: "chart-title" }, result.configuration.title));
    drawAxes(svg, result, margin, plotWidth, plotHeight, height);
    const typeNames = ["bar", "line", "histogram", "scatter", "doughnut"];
    const configuredType = result.configuration.type;
    const type = typeof configuredType === "number" ? typeNames[configuredType] : configuredType.toLowerCase();
    if (!type) throw new Error("Unsupported chart type.");
    if (type === "doughnut") {
        drawDoughnut(svg, result.points, width / 2, margin.top + plotHeight / 2);
    } else if (type === "line") {
        drawLine(svg, result.points, margin, plotWidth, plotHeight);
    } else if (type === "scatter") {
        drawScatter(svg, result.points, margin, plotWidth, plotHeight);
    } else {
        drawBars(svg, result.points, margin, plotWidth, plotHeight, type === "histogram");
    }

    drawLegend(svg, result.points, width, margin.top + plotHeight + 78);
    container.append(svg);
}

export function clearChart(container) {
    if (!container) return;
    container.replaceChildren();
}

export function downloadChart(container, title) {
    if (!container) return;
    const svg = container.querySelector("svg");
    if (!svg) return;
    const clone = svg.cloneNode(true);
    clone.setAttribute("xmlns", svgNamespace);
    const blob = new Blob([new XMLSerializer().serializeToString(clone)], { type: "image/svg+xml;charset=utf-8" });
    downloadBlob(blob, `${safeName(title)}.svg`);
}

export function downloadFile(fileName, bytes, contentType) {
    const blob = new Blob([new Uint8Array(bytes)], { type: contentType });
    downloadBlob(blob, fileName);
}

function drawAxes(svg, result, margin, plotWidth, plotHeight, height) {
    const left = margin.left;
    const top = margin.top;
    const bottom = top + plotHeight;
    svg.append(element("line", { x1: left, y1: top, x2: left, y2: bottom, class: "chart-axis" }));
    svg.append(element("line", { x1: left, y1: bottom, x2: left + plotWidth, y2: bottom, class: "chart-axis" }));
    svg.append(element("text", { x: 18, y: top + plotHeight / 2, transform: `rotate(-90 18 ${top + plotHeight / 2})`, "text-anchor": "middle", class: "chart-axis-label" }, result.yAxisLabel));
    svg.append(element("text", { x: left + plotWidth / 2, y: height - 14, "text-anchor": "middle", class: "chart-axis-label" }, result.xAxisLabel));
}

function drawBars(svg, points, margin, plotWidth, plotHeight, histogram) {
    if (!points.length) return;
    const max = Math.max(1, ...points.map(point => point.value));
    const slot = plotWidth / points.length;
    const barWidth = Math.max(2, Math.min(42, slot * (histogram ? 0.88 : 0.68)));
    points.forEach((point, index) => {
        const barHeight = Math.max(0, point.value / max * (plotHeight - 24));
        const x = margin.left + index * slot + (slot - barWidth) / 2;
        const y = margin.top + plotHeight - barHeight;
        const bar = element("rect", { x, y, width: barWidth, height: barHeight, rx: 2, fill: colorFor(point.group, index) });
        bar.append(element("title", {}, `${point.label}: ${format(point.value)}${point.group ? ` (${point.group})` : ""}`));
        svg.append(bar);
        if (!histogram && points.length <= 25) {
            svg.append(element("text", { x: x + barWidth / 2, y: margin.top + plotHeight + 18, transform: `rotate(-35 ${x + barWidth / 2} ${margin.top + plotHeight + 18})`, "text-anchor": "end", class: "chart-tick" }, truncate(point.label, 22)));
        }
    });
}

function drawLine(svg, points, margin, plotWidth, plotHeight) {
    if (!points.length) return;
    const values = points.map(point => point.value);
    const min = Math.min(0, ...values);
    const max = Math.max(1, ...values);
    const range = max - min || 1;
    const coordinates = points.map((point, index) => ({
        x: margin.left + (points.length === 1 ? 0 : index / (points.length - 1) * plotWidth),
        y: margin.top + plotHeight - (point.value - min) / range * (plotHeight - 24),
        point
    }));
    const series = groupBy(coordinates, item => item.point.group || "Series");
    [...series.entries()].forEach(([name, items], index) => {
        if (items.length > 1) {
            svg.append(element("polyline", { points: items.map(item => `${item.x},${item.y}`).join(" "), fill: "none", stroke: palette[index % palette.length], "stroke-width": 3, class: "chart-line" }));
        }
        items.forEach(item => {
            const dot = element("circle", { cx: item.x, cy: item.y, r: 4, fill: palette[index % palette.length] });
            dot.append(element("title", {}, `${item.point.label}: ${format(item.point.value)}${name === "Series" ? "" : ` (${name})`}`));
            svg.append(dot);
        });
    });
}

function drawScatter(svg, points, margin, plotWidth, plotHeight) {
    if (!points.length) return;
    const xs = points.map(point => Number(point.label));
    const ys = points.map(point => point.value);
    const minX = Math.min(...xs), maxX = Math.max(...xs), minY = Math.min(0, ...ys), maxY = Math.max(1, ...ys);
    points.forEach((point, index) => {
        const x = margin.left + ((xs[index] - minX) / (maxX - minX || 1)) * plotWidth;
        const y = margin.top + plotHeight - ((point.value - minY) / (maxY - minY || 1)) * (plotHeight - 24);
        const dot = element("circle", { cx: x, cy: y, r: 4.5, fill: colorFor(point.group, index), opacity: 0.82 });
        dot.append(element("title", {}, `${point.label}, ${format(point.value)}${point.group ? ` (${point.group})` : ""}`));
        svg.append(dot);
    });
}

function drawDoughnut(svg, points, centerX, centerY) {
    const positive = points.map(point => ({ ...point, value: Math.max(0, point.value) })).filter(point => point.value > 0);
    const total = positive.reduce((sum, point) => sum + point.value, 0);
    if (!total) return;
    let angle = -Math.PI / 2;
    const radius = 130;
    positive.forEach((point, index) => {
        const nextAngle = angle + point.value / total * Math.PI * 2;
        const large = nextAngle - angle > Math.PI ? 1 : 0;
        const start = [centerX + radius * Math.cos(angle), centerY + radius * Math.sin(angle)];
        const end = [centerX + radius * Math.cos(nextAngle), centerY + radius * Math.sin(nextAngle)];
        const path = element("path", { d: `M ${centerX} ${centerY} L ${start[0]} ${start[1]} A ${radius} ${radius} 0 ${large} 1 ${end[0]} ${end[1]} Z`, fill: colorFor(point.group, index), stroke: "#090b09", "stroke-width": 2 });
        path.append(element("title", {}, `${point.label}: ${format(point.value)}`));
        svg.append(path);
        angle = nextAngle;
    });
    svg.append(element("circle", { cx: centerX, cy: centerY, r: 70, fill: "#101410" }));
    svg.append(element("text", { x: centerX, y: centerY + 5, "text-anchor": "middle", class: "chart-doughnut-total" }, format(total)));
}

function drawLegend(svg, points, width, y) {
    const groups = [...new Set(points.map(point => point.group).filter(Boolean))];
    if (!groups.length) return;
    const startX = Math.max(20, width / 2 - groups.length * 62);
    groups.slice(0, 6).forEach((group, index) => {
        const x = startX + index * 124;
        svg.append(element("circle", { cx: x, cy: y, r: 5, fill: colorFor(group, index) }));
        svg.append(element("text", { x: x + 10, y: y + 4, class: "chart-legend" }, truncate(group, 16)));
    });
}

function groupBy(items, selector) {
    const groups = new Map();
    for (const item of items) {
        const key = selector(item);
        if (!groups.has(key)) groups.set(key, []);
        groups.get(key).push(item);
    }
    return groups;
}

function element(name, attributes = {}, text = null) {
    const node = document.createElementNS(svgNamespace, name);
    for (const [key, value] of Object.entries(attributes)) node.setAttribute(key, String(value));
    if (text !== null) node.textContent = text;
    return node;
}

function colorFor(group, index) {
    if (group) {
        let hash = 0;
        for (const character of group) hash = (hash * 31 + character.charCodeAt(0)) | 0;
        return palette[((hash % palette.length) + palette.length) % palette.length];
    }
    return palette[index % palette.length];
}

function format(value) {
    return Number(value).toLocaleString(undefined, { maximumFractionDigits: 3 });
}

function truncate(value, limit) {
    return value.length > limit ? `${value.slice(0, limit - 1)}…` : value;
}

function safeName(value) {
    return value.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "") || "chart";
}

function downloadBlob(blob, fileName) {
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName;
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 0);
}
