import { addSkillToList, removeSkillFromList } from './skills-utils';

describe('skills utilities', () => {
  it('adds trimmed unique skills', () => {
    const skills = [{ name: 'Angular' }];
    let result = skills;
    addSkillToList(' TypeScript ; Angular ', skills, value => result = value, () => undefined);
    expect(result).toEqual([{ name: 'Angular' }, { name: 'TypeScript' }]);
  });

  it('removes a skill without mutating unrelated values', () => {
    const skills = [{ name: 'Angular' }, { name: 'C#' }];
    let result = skills;
    removeSkillFromList('Angular', skills, value => result = value, () => undefined);
    expect(result).toEqual([{ name: 'C#' }]);
  });
});
