import { EndodonticRecord } from './dental-api.service';

// Persisted values 3/4/5 belong to the original five-stage workflow.
// Keep those values stable; legacy cleaning/shaping (3) resumes at step 2.
export const ROOT_CANAL_STAGES = [
  { value: 1, number: 1, en: 'Access cavity' },
  { value: 2, number: 2, en: 'Working length and final file size' },
  { value: 4, number: 3, en: 'Obturation' },
  { value: 9, number: 4, en: 'Post decision' },
];

export type RestorationType = 'composite' | 'post-core' | 'post-core-crown' | 'crown' | 'crown-only';
export function plannedRestoration(needsPost: boolean, needsCrown: boolean): RestorationType {
  if (needsPost) return needsCrown ? 'post-core-crown' : 'post-core';
  return needsCrown ? 'crown' : 'composite';
}

export function rootCanalStages(mode: RestorationType = 'composite') {
  if (mode === 'crown-only') return [{value:8,number:1,en:'Crown'}];
  return [
    ...ROOT_CANAL_STAGES,
    ...(['post-core', 'post-core-crown'].includes(mode) ? [{ value: 7, en: 'Post' }] : []),
    { value: 5, en: 'Core build-up' },
    { value: 10, en: 'Crown decision' },
    ...(['crown', 'post-core-crown'].includes(mode) ? [{ value: 8, en: 'Crown' }] : []),
  ].map((step, index) => ({ ...step, number: index + 1 }));
}
export interface CrownDraft { type:string; material:string; shade:string; laboratory:string; step:number; completed:boolean[]; dates:string[]; notes:string[]; temporary:boolean; }
export interface RootStepProgress {completed:boolean;completedAt?:string;recordedAt?:string;visitDate?:string;appointmentId?:string;doctorUserId?:string;legacyImported?:boolean;details?:unknown;}
export interface ClinicalWorkflow { version:1; flowVersion?:2;revision?:string;progress?:Record<string,RootStepProgress>;billingCatalogIds?:Record<string,string>;decisionsMade?:boolean;postDecisionMade?:boolean;crownDecisionMade?:boolean;endoQuickClosed?:boolean;endoQuickCloseRequested?:boolean;postDone?:boolean;temporaryRequested?:boolean;finalMaterial:string|null; needsPost:boolean; postSize:string; needsCrown:boolean; obturationDone:boolean; crown:CrownDraft; unselectedCanals?:RootCanalDraft['canals']; }
export function workflowFor(draft:RootCanalDraft):ClinicalWorkflow {
  const flow=draft.workflow ??= {version:1,flowVersion:2,progress:{},billingCatalogIds:{},postDone:false,finalMaterial:draft.stage===6?'composite':null,needsPost:['post-core','post-core-crown'].includes(draft.restorationType??''),postSize:'',needsCrown:['crown','post-core-crown','crown-only'].includes(draft.restorationType??''),obturationDone:[5,6,7,8,9,10].includes(draft.stage),crown:{type:'',material:'',shade:'',laboratory:'',step:1,completed:Array(5).fill(draft.stage===6),dates:Array(5).fill(''),notes:Array(5).fill(''),temporary:false}};
  flow.progress??={};flow.billingCatalogIds??={};return flow;
}
export function serializeWorkflow(draft:RootCanalDraft) {
  const flow = workflowFor(draft);
  return JSON.stringify({ ...flow, unselectedCanals: flow.endoQuickCloseRequested || flow.endoQuickClosed ? [] : draft.canals.filter(c => c.enabled === false) });
}

export function isEndoQuickClosed(record: EndodonticRecord): boolean {
  try { return JSON.parse(record.workflowJson ?? '{}').endoQuickClosed === true; } catch { return false; }
}
export interface RootCanalDraft {
  workflow?:ClinicalWorkflow;
  restorationType?: RestorationType;
  postType?: 'fiber' | 'metal' | 'custom' | null;
  postCanal?: string | null;
  stage: number;
  notes: string;
  canals: { name: string; lengthMm: number | null; finalFileSize: string; notes?: string; enabled?:boolean }[];
}

// Clinic-provided templates. Existing extra canals are preserved when resuming.
export function rootCanalNames(tooth: number): string[] {
  const quadrant = Math.floor(tooth / 10), position = tooth % 10;
  if (quadrant < 1 || quadrant > 4 || position < 1 || position > 8) return [];
  if (position <= 3) return ['Canal 1'];
  const upper = quadrant <= 2;
  if (position <= 5) return upper ? ['B', 'P'] : ['B', 'L'];
  return upper ? position === 8 ? ['MB', 'DB', 'P'] : ['MB', 'MB2', 'DB', 'P'] : ['MB', 'ML', 'DB', 'DL'];
}

export function rootCanalDraft(tooth: number, record?: EndodonticRecord): RootCanalDraft {
  let workflow:ClinicalWorkflow|undefined;
  try { const parsed=record?.workflowJson ? JSON.parse(record.workflowJson) : undefined; if(parsed?.version===1)workflow=parsed; } catch {}
  const names = workflow ? [...(record?.canals.map(c=>c.name) ?? []),...(workflow.unselectedCanals?.map(c=>c.name) ?? [])] : rootCanalNames(tooth);
  for (const canal of record?.canals ?? []) if (!names.some(name => name.toLowerCase() === canal.name.toLowerCase())) names.push(canal.name);
  let stage = record?.stage ?? 1;
  let restorationType = record?.restorationType ?? undefined;
  if (record && restorationType !== 'crown-only' && stage !== 6) {
    const needsPost = workflow?.needsPost || restorationType === 'post-core' || restorationType === 'post-core-crown';
    const needsCrown = workflow?.needsCrown || restorationType === 'crown' || restorationType === 'post-core-crown';
    if (workflow) {
      workflow.needsPost = needsPost;
      workflow.needsCrown = needsCrown;
      restorationType = plannedRestoration(needsPost, needsCrown);
    }
    if (workflow?.flowVersion === 2 && !workflow.endoQuickClosed && (workflow.progress?.['obturation']?.completed || workflow.progress?.['core']?.completed)) {
      if (!(workflow.postDecisionMade ?? (workflow.decisionsMade || needsPost))) stage = 9;
      else if (needsPost && !workflow.progress?.['post']?.completed) stage = 7;
      else if (!workflow.progress?.['core']?.completed) stage = 5;
      else if (!(workflow.crownDecisionMade ?? workflow.decisionsMade)) stage = 10;
    } else if (workflow?.flowVersion !== 2 && stage === 5) {
      stage = needsPost ? 7 : 9;
    } else if (workflow?.flowVersion !== 2 && stage === 7) {
      stage = 4;
    }
  }
  return { workflow,restorationType,postType:record?.postType ?? null,postCanal:record?.postCanal ?? null,stage,notes:record?.notes ?? '',canals:names.map(name=>{
    const saved=record?.canals.find(c=>c.name.toLowerCase()===name.toLowerCase());
    const hidden=workflow?.unselectedCanals?.find(c=>c.name===name);
    return {name,lengthMm:saved?.lengthMm ?? hidden?.lengthMm ?? null,finalFileSize:saved?.finalFileSize ?? hidden?.finalFileSize ?? '',notes:saved?.notes ?? hidden?.notes,enabled:!hidden};
  }) };
}
