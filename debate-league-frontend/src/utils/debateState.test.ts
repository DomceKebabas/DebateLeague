import { describe, it, expect } from 'vitest';
import {
    allMembersSubmitted,
    findMyMember,
    findMyTeam,
    findMyVote,
    isBeingEvaluated,
    isWaitingForEvaluation,
} from './debateState';

const teams = [
    { id: 1, isPro: true, members: [{ userId: 'a' }, { userId: 'b' }] },
    { id: 2, isPro: false, members: [{ userId: 'c' }] },
];

describe('debateState', () => {
    it('finds my team and member', () => {
        const team = findMyTeam(teams, 'c');
        expect(team?.id).toBe(2);
        expect(findMyMember(team, 'c')?.userId).toBe('c');
        expect(findMyTeam(teams, 'zzz')).toBeUndefined();
        expect(findMyTeam(teams, undefined)).toBeUndefined();
    });

    it('finds my vote', () => {
        expect(findMyVote([{ userId: 'a', isPro: true }], 'a')?.isPro).toBe(true);
        expect(findMyVote([], 'a')).toBeUndefined();
    });

    it('knows when everyone has submitted', () => {
        expect(allMembersSubmitted([], [])).toBe(false);
        expect(allMembersSubmitted(teams, [{ userId: 'a' }, { userId: 'b' }])).toBe(false);
        // a repeated author does not count twice
        expect(
            allMembersSubmitted(teams, [{ userId: 'a' }, { userId: 'a' }, { userId: 'b' }]),
        ).toBe(false);
        expect(
            allMembersSubmitted(teams, [{ userId: 'a' }, { userId: 'b' }, { userId: 'c' }]),
        ).toBe(true);
    });

    it('groups the two evaluating statuses', () => {
        expect(isBeingEvaluated({ status: 'AwaitingEvaluation' })).toBe(true);
        expect(isBeingEvaluated({ status: 'Evaluating' })).toBe(true);
        expect(isBeingEvaluated({ status: 'Active' })).toBe(false);
    });
});

describe('isWaitingForEvaluation', () => {
    it('waits while the server scores the debate', () => {
        expect(isWaitingForEvaluation({ status: 'Evaluating' }, false, false)).toBe(true);
    });
    it('waits right after the last argument, before the status changes', () => {
        expect(isWaitingForEvaluation({ status: 'Active' }, true, false)).toBe(true);
        expect(isWaitingForEvaluation({ status: 'Active' }, true, true)).toBe(false);
    });
    it('never waits once the debate is finished', () => {
        expect(isWaitingForEvaluation({ status: 'Evaluated' }, true, false)).toBe(false);
        expect(isWaitingForEvaluation({ status: 'Closed' }, true, false)).toBe(false);
    });
});
