/** Site job store record (spec 008, US5). Visitors get a job id at once; workflows await the job. */
export type JobState = "queued" | "running" | "done" | "failed" | "offline";

export interface Job {
  id: string;
  endpoint: string;
  tool: string;
  state: JobState;
  source?: "local" | "cloud";
  localOnly: boolean;
  attempts: number;
  createdAt: Date;
  finishedAt?: Date;
}
