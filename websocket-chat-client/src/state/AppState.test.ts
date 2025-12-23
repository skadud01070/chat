import { describe, it, expect, vi, beforeEach } from 'vitest';
import { AppState } from './AppState';

describe('AppState', () => {
    let state: AppState;

    beforeEach(() => {
        // AppState is a singleton, but for testing we might want to reset it
        // Or create a new instance if the constructor is accessible (it's private in Singleton)
        // For simplicity, we'll just use the instance and reset its state
        state = AppState.getInstance();
        state.setState({
            user: null,
            rooms: [],
            currentRoom: null,
            messages: [],
            isConnected: false
        });
    });

    it('should initialize with default state', () => {
        expect(state.getCurrentUser()).toBeNull();
        expect(state.getRooms()).toEqual([]);
    });

    it('should update state and emit event', () => {
        const listener = vi.fn();
        state.on('stateChanged', listener);

        const user = { UserId: 1, Username: 'test' };
        state.setState({ user });

        expect(state.getCurrentUser()).toEqual(user);
        expect(listener).toHaveBeenCalledWith(expect.objectContaining({ user }));
    });

    it('should return immutable state copy', () => {
        const stateCopy1 = state.getState();
        const stateCopy2 = state.getState();

        expect(stateCopy1).not.toBe(stateCopy2); // Different objects
        expect(stateCopy1).toEqual(stateCopy2); // Same content
    });
});
