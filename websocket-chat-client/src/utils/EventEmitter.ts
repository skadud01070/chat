export class EventEmitter<EventMap> {
    private listeners: Map<keyof EventMap, Set<Function>> = new Map();

    on<K extends keyof EventMap>(event: K, listener: (data: EventMap[K]) => void): void {
        if (!this.listeners.has(event)) {
            this.listeners.set(event, new Set());
        }
        this.listeners.get(event)!.add(listener);
    }

    off<K extends keyof EventMap>(event: K, listener: (data: EventMap[K]) => void): void {
        this.listeners.get(event)?.delete(listener);
    }

    emit<K extends keyof EventMap>(event: K, data: EventMap[K]): void {
        this.listeners.get(event)?.forEach(listener => listener(data));
    }
}
