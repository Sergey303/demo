import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingWorkflowControllerCreateBusinessTransport.metadata.generated.json";
import type { BusinessView } from "../booking-workflow/types/BusinessView.generated";import type { CreateBusinessInput } from "../booking-workflow/types/CreateBusinessInput.generated";
export const bookingWorkflowControllerCreateBusinessTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingWorkflowControllerCreateBusinessTransport = defineEndpointTransport<CreateBusinessInput, BusinessView>(bookingWorkflowControllerCreateBusinessTransportMetadata);
