"""Локальная карта пройденных секций. Запуск: python view_walk.py 1"""
import argparse
import gzip
import json
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from urllib.request import ProxyHandler, build_opener

import matplotlib.pyplot as plt
import numpy as np
from matplotlib.collections import LineCollection


def load_map(path):
    with gzip.open(path, "rt", encoding="utf-8-sig") as file:
        rows = json.load(file)
    if not rows:
        raise ValueError("Архив не содержит секций")
    keys = {key.lower(): key for key in rows[0]}
    def column(name, dtype=float):
        key = keys[name]
        return np.fromiter((row[key] for row in rows), dtype=dtype, count=len(rows))

    ids = column("id", np.int64)
    streets = column("streetid", np.int64)
    lines = np.column_stack([column(p + axis) for p in ("start", "end")
                             for axis in ("longitude", "latitude")])
    return ids, streets, lines.reshape(-1, 2, 2)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("user", type=int, nargs="?", default=1, help="UserId из sync")
    parser.add_argument("--city", type=int, default=27503892)
    parser.add_argument("--port", type=int, default=5073)
    parser.add_argument("--interval", type=int, default=10, help="Обновление в секундах")
    args = parser.parse_args()
    path = Path(__file__).resolve().parent / "walker" / "Maps" / f"{args.city}.json.gz"
    if not path.is_file():
        parser.error(f"Нет карты {path}")
    url = f"http://127.0.0.1:{args.port}/api/map/{args.city}/walked?userId={args.user}"
    opener = build_opener(ProxyHandler({}))
    def fetch():
        with opener.open(url, timeout=5) as response:
            data = json.load(response)
        if not isinstance(data, list):
            raise ValueError("Ожидался массив ID секций")
        return [int(value) for value in data]

    print("Читаю карту...", flush=True)
    ids, streets, lines = load_map(path)
    fig, ax = plt.subplots(figsize=(12, 8), facecolor="#101926")
    fig.canvas.manager.set_window_title(f"Walker   •   User {args.user}   •   {args.city}")
    fig.subplots_adjust(left=0, right=1, bottom=.08, top=.91)
    ax.set_facecolor("#142133")
    ax.set_xticks([])
    ax.set_yticks([])
    aspect = 1 / np.cos(np.radians(lines[:, :, 1].mean()))
    ax.set_aspect(aspect, adjustable="box")
    status = fig.text(.02, .947, "Загружаю прогресс…", color="#51f3b3", fontsize=13)
    detail = fig.text(.02, .018, "", color="#ffca65", fontsize=9)
    fig.text(.02, .048, "Колесо — масштаб     Клик — ID секции     F — весь путь     R — обновить",
             color="#dce8f6", fontsize=10)
    fig.text(.98, .018, "© OpenStreetMap contributors", ha="right", color="#a9bed1")
    roads = LineCollection([], colors="#60758b", linewidths=.68)
    walked = LineCollection([], colors="#44f2ad", linewidths=3, capstyle="round")
    selected = LineCollection([], colors="#ffbf44", linewidths=4)
    for collection in (roads, walked, selected):
        ax.add_collection(collection, autolim=False)
    bounds = np.stack((lines.min(axis=1), lines.max(axis=1)), axis=1)
    mask = np.zeros(len(ids), dtype=bool)

    def redraw(_=None):
        x0, x1 = ax.get_xlim()
        y0, y1 = ax.get_ylim()
        visible = ((bounds[:, 1, 0] >= x0) & (bounds[:, 0, 0] <= x1) &
                   (bounds[:, 1, 1] >= y0) & (bounds[:, 0, 1] <= y1))
        roads.set_segments(lines[visible])
        walked.set_segments(lines[visible & mask])

    def fit():
        points = lines[mask] if mask.any() else lines
        x, y = points.reshape(-1, 2).T
        px, py = max(np.ptp(x)*.1, .0015), max(np.ptp(y)*.1, .001)
        ratio = aspect * fig.bbox.width / (fig.bbox.height * .83)
        width = max(np.ptp(x)+2*px, (np.ptp(y)+2*py)*ratio)
        cx, cy = (x.min()+x.max())/2, (y.min()+y.max())/2
        ax.set_xlim(cx-width/2, cx+width/2, emit=False)
        ax.set_ylim(cy-width/(2*ratio), cy+width/(2*ratio), emit=False)
        redraw()
        fig.canvas.draw_idle()

    def zoom(event):
        if event.inaxes != ax:
            return
        factor = .72 if event.button == "up" else 1/.72
        for axis, center in ((ax.xaxis, event.xdata), (ax.yaxis, event.ydata)):
            limits = center + (np.array(axis.get_view_interval()) - center) * factor
            axis.set_view_interval(*limits, ignore=True)
        redraw()
        fig.canvas.draw_idle()

    def pick(event):
        if event.inaxes != ax or event.button != 1 or not mask.any():
            return
        indices = np.flatnonzero(mask)
        pixels = ax.transData.transform(lines[indices].reshape(-1, 2)).reshape(-1, 2, 2)
        a = pixels[:, 0]
        v = pixels[:, 1] - a
        w = [event.x, event.y] - a
        t = np.clip((v*w).sum(1) / np.maximum((v*v).sum(1), 1e-12), 0, 1)
        dist = np.linalg.norm(w - t[:, None]*v, axis=1)
        if dist.min() <= 12:
            i = indices[dist.argmin()]
            selected.set_segments([lines[i]])
            detail.set_text(f"Секция {ids[i]}     Дорога OSM {streets[i]}")
        else:
            selected.set_segments([])
            detail.set_text("")
        fig.canvas.draw_idle()

    pool = ThreadPoolExecutor(max_workers=1)
    pending = None
    def refresh():
        nonlocal pending
        if pending is None:
            pending = pool.submit(fetch)

    def receive():
        nonlocal pending
        if pending is None or not pending.done():
            return
        try:
            values = pending.result()
            unique = set(values)
            first = not mask.any()
            new_mask = np.isin(ids, list(unique))
            count = int(new_mask.sum())
            status.set_text(f"Пользователь {args.user}    •    Записей {len(values)}    •    "
                            f"Уникальных {len(unique)}    •    На карте {count}")
            if not np.array_equal(mask, new_mask):
                mask[:] = new_mask
                selected.set_segments([])
                detail.set_text("")
                if first or not mask.any():
                    fit()
                else:
                    walked.set_segments(lines[mask])
        except Exception as error:
            status.set_text(f"Ошибка API на порту {args.port}. Проверь сервер. R — повторить")
            print(error, file=sys.stderr)
        pending = None
        fig.canvas.draw_idle()

    ax.callbacks.connect("xlim_changed", redraw)
    ax.callbacks.connect("ylim_changed", redraw)
    fig.canvas.mpl_connect("scroll_event", zoom)
    fig.canvas.mpl_connect("button_press_event", pick)
    fig.canvas.mpl_connect("key_press_event", lambda e: fit() if e.key == "f"
                           else refresh() if e.key == "r" else None)
    plt.rcParams["keymap.fullscreen"] = []
    plt.rcParams["keymap.home"] = ["h", "home"]
    timer = fig.canvas.new_timer(interval=250)
    timer.add_callback(receive)
    poll = fig.canvas.new_timer(interval=max(2, args.interval)*1000)
    poll.add_callback(refresh)
    refresh()
    try:
        pending.result(timeout=1)
    except Exception:
        pass
    receive()
    if not mask.any():
        fit()
    timer.start()
    poll.start()
    plt.show()
    pool.shutdown(wait=False)


if __name__ == "__main__":
    main()
